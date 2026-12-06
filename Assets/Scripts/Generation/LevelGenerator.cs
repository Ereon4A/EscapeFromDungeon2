using System;
using System.Collections.Generic;

namespace EscapeFromDungeon.Generation
{
    /// <summary>Tunable inputs of level generation.</summary>
    public sealed class GenerationSettings
    {
        public IReadOnlyList<RoomTemplate> Templates { get; set; } = Array.Empty<RoomTemplate>();

        /// <summary>Total number of modules on a floor, start, exit and corridors included.</summary>
        public int MinRooms { get; set; } = 12;
        public int MaxRooms { get; set; } = 20;

        public int ChestCount { get; set; } = 4;
        public int EnemyCount { get; set; } = 1;

        /// <summary>Enemies only spawn in rooms at least this many steps away from the start room.</summary>
        public int MinEnemyDistanceFromStart { get; set; } = 2;

        /// <summary>How many layouts to try before giving up.</summary>
        public int MaxAttempts { get; set; } = 20;
    }

    public sealed class LevelGenerationException : Exception
    {
        public LevelGenerationException(string message) : base(message)
        {
        }
    }

    /// <summary>
    /// Builds a level by attaching room templates to each other through their doorways.
    /// Deterministic: the same seed and settings always give the same layout,
    /// which is what lets every client rebuild the host's level from the seed alone.
    ///
    /// Algorithm:
    /// 1. Place a Start room at the origin.
    /// 2. Repeatedly take a random open doorway and attach a Room/Corridor template
    ///    (weighted pick, any rotation) whose doorway faces back; skip it if it overlaps.
    /// 3. Attach the Exit room at the open doorway farthest from the start.
    /// 4. Unused doorways become walls. Pick chest, enemy and decor spots from the markers.
    /// If a layout comes out too small, retry with a seed derived from the original one.
    /// </summary>
    public sealed class LevelGenerator
    {
        public LevelLayout Generate(int seed, GenerationSettings settings)
        {
            Validate(settings);

            var shapes = new List<RoomShape[]>(settings.Templates.Count);
            foreach (RoomTemplate template in settings.Templates)
            {
                shapes.Add(new[]
                {
                    new RoomShape(template, 0), new RoomShape(template, 1),
                    new RoomShape(template, 2), new RoomShape(template, 3)
                });
            }

            var attemptSeeds = new Random(seed);
            for (int attempt = 0; attempt < settings.MaxAttempts; attempt++)
            {
                var run = new Attempt(new Random(attemptSeeds.Next()), settings, shapes);
                if (run.TryBuild(out LevelLayout layout))
                {
                    layout.Attempt = attempt;
                    return layout;
                }
            }

            throw new LevelGenerationException(
                $"Could not generate a level with seed {seed} in {settings.MaxAttempts} attempts. " +
                "Add more room templates, more doorways, or lower MinRooms.");
        }

        private static void Validate(GenerationSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.Templates == null) throw new ArgumentException("Templates are not set", nameof(settings));
            if (settings.MinRooms < 2) throw new ArgumentException("MinRooms must be at least 2 (start and exit)", nameof(settings));
            if (settings.MaxRooms < settings.MinRooms) throw new ArgumentException("MaxRooms is less than MinRooms", nameof(settings));
            if (settings.MaxAttempts < 1) throw new ArgumentException("MaxAttempts must be positive", nameof(settings));

            bool hasStart = false, hasExit = false, hasFiller = false;
            foreach (RoomTemplate template in settings.Templates)
            {
                if (template == null) throw new ArgumentException("Templates contain null", nameof(settings));
                hasStart |= template.Kind == RoomKind.Start;
                hasExit |= template.Kind == RoomKind.Exit;
                hasFiller |= template.Kind == RoomKind.Room || template.Kind == RoomKind.Corridor;
            }

            if (!hasStart) throw new ArgumentException("No Start room template", nameof(settings));
            if (!hasExit) throw new ArgumentException("No Exit room template", nameof(settings));
            if (!hasFiller) throw new ArgumentException("No Room or Corridor templates", nameof(settings));
        }

        private readonly struct OpenDoor
        {
            public readonly int Room;
            public readonly int Door;

            public OpenDoor(int room, int door)
            {
                Room = room;
                Door = door;
            }
        }

        /// <summary>One try at building a layout. All randomness comes from its own Random.</summary>
        private sealed class Attempt
        {
            private readonly Random _random;
            private readonly GenerationSettings _settings;
            private readonly List<RoomShape[]> _shapes;

            private readonly List<PlacedRoom> _rooms = new List<PlacedRoom>();
            private readonly List<int> _roomTemplate = new List<int>();
            private readonly List<List<int>> _neighbours = new List<List<int>>();
            private readonly List<RoomConnection> _connections = new List<RoomConnection>();
            private readonly HashSet<Cell> _occupied = new HashSet<Cell>();
            private readonly HashSet<Cell> _connectedDoors = new HashSet<Cell>();
            private readonly int[] _useCount;

            public Attempt(Random random, GenerationSettings settings, List<RoomShape[]> shapes)
            {
                _random = random;
                _settings = settings;
                _shapes = shapes;
                _useCount = new int[shapes.Count];
            }

            public bool TryBuild(out LevelLayout layout)
            {
                layout = null;

                int start = PickWeighted(kind => kind == RoomKind.Start);
                Place(start, _random.Next(4), new Cell(0, 0));

                int target = _random.Next(_settings.MinRooms, _settings.MaxRooms + 1);
                var open = new List<OpenDoor>();
                var failed = new List<OpenDoor>();
                AddDoors(0, skipDoor: -1, open);

                // Keep one slot for the exit
                while (_rooms.Count < target - 1 && open.Count > 0)
                {
                    int pick = _random.Next(open.Count);
                    OpenDoor door = open[pick];
                    open.RemoveAt(pick);

                    if (TryAttach(door, IsFiller, out int newRoom, out int usedDoor))
                        AddDoors(newRoom, usedDoor, open);
                    else
                        failed.Add(door);
                }

                if (_rooms.Count < _settings.MinRooms - 1) return false;
                if (!TryAttachExit(open, failed, out int exitRoom)) return false;

                // The exit must be the farthest room; if the far doorways had no space for it, retry
                int[] fromStart = Distances(0);
                for (int room = 0; room < _rooms.Count; room++)
                {
                    if (fromStart[room] > fromStart[exitRoom]) return false;
                }

                layout = BuildLayout(exitRoom, fromStart);
                return layout != null;
            }

            private static bool IsFiller(RoomKind kind) => kind == RoomKind.Room || kind == RoomKind.Corridor;

            private bool TryAttachExit(List<OpenDoor> open, List<OpenDoor> failed, out int exitRoom)
            {
                int[] distance = Distances(0);

                var candidates = new List<OpenDoor>(open.Count + failed.Count);
                candidates.AddRange(open);
                candidates.AddRange(failed);

                // Farthest doorway first; ties broken by index so the order is deterministic
                candidates.Sort((a, b) =>
                {
                    int byDistance = distance[b.Room].CompareTo(distance[a.Room]);
                    if (byDistance != 0) return byDistance;
                    int byRoom = a.Room.CompareTo(b.Room);
                    return byRoom != 0 ? byRoom : a.Door.CompareTo(b.Door);
                });

                foreach (OpenDoor door in candidates)
                {
                    if (TryAttach(door, kind => kind == RoomKind.Exit, out exitRoom, out _)) return true;
                }

                exitRoom = -1;
                return false;
            }

            private bool TryAttach(OpenDoor open, Func<RoomKind, bool> kindFilter, out int newRoom, out int usedDoor)
            {
                newRoom = -1;
                usedDoor = -1;

                PlacedRoom from = _rooms[open.Room];
                Doorway doorway = from.Shape.Doorways[open.Door];
                Cell doorCell = from.ToLevel(doorway.Position);
                Cell targetCell = doorCell.Step(doorway.Facing);
                if (_occupied.Contains(targetCell)) return false;

                Direction needed = doorway.Facing.Opposite();

                foreach (int template in WeightedOrder(kindFilter))
                {
                    var options = new List<(int rotation, int door)>();
                    for (int rotation = 0; rotation < 4; rotation++)
                    {
                        IReadOnlyList<Doorway> doors = _shapes[template][rotation].Doorways;
                        for (int i = 0; i < doors.Count; i++)
                        {
                            if (doors[i].Facing == needed) options.Add((rotation, i));
                        }
                    }
                    Shuffle(options);

                    foreach ((int rotation, int door) in options)
                    {
                        RoomShape shape = _shapes[template][rotation];
                        Cell origin = targetCell - shape.Doorways[door].Position;
                        if (!Fits(shape, origin)) continue;

                        newRoom = Place(template, rotation, origin);
                        usedDoor = door;
                        Connect(open.Room, doorCell, newRoom, targetCell);
                        return true;
                    }
                }

                return false;
            }

            private bool Fits(RoomShape shape, Cell origin)
            {
                foreach (Cell cell in shape.OccupiedCells)
                {
                    if (_occupied.Contains(cell + origin)) return false;
                }
                return true;
            }

            private int Place(int template, int rotation, Cell origin)
            {
                RoomShape shape = _shapes[template][rotation];
                int index = _rooms.Count;
                _rooms.Add(new PlacedRoom(index, shape, origin));
                _roomTemplate.Add(template);
                _neighbours.Add(new List<int>());
                _useCount[template]++;

                foreach (Cell cell in shape.OccupiedCells) _occupied.Add(cell + origin);
                return index;
            }

            private void Connect(int roomA, Cell doorA, int roomB, Cell doorB)
            {
                _connections.Add(new RoomConnection(roomA, doorA, roomB, doorB));
                _connectedDoors.Add(doorA);
                _connectedDoors.Add(doorB);
                _neighbours[roomA].Add(roomB);
                _neighbours[roomB].Add(roomA);
            }

            private void AddDoors(int room, int skipDoor, List<OpenDoor> open)
            {
                int count = _rooms[room].Shape.Doorways.Count;
                for (int i = 0; i < count; i++)
                {
                    if (i != skipDoor) open.Add(new OpenDoor(room, i));
                }
            }

            /// <summary>Template indices of the wanted kind, ordered by a weighted random draw.</summary>
            private List<int> WeightedOrder(Func<RoomKind, bool> kindFilter)
            {
                var indices = new List<int>();
                var keys = new List<double>();

                for (int i = 0; i < _settings.Templates.Count; i++)
                {
                    RoomTemplate template = _settings.Templates[i];
                    if (!kindFilter(template.Kind)) continue;
                    if (template.MaxPerFloor > 0 && _useCount[i] >= template.MaxPerFloor) continue;

                    // Efraimidis-Spirakis: sorting by u^(1/w) is a weighted shuffle
                    indices.Add(i);
                    keys.Add(Math.Pow(_random.NextDouble(), 1.0 / template.Weight));
                }

                var order = new List<int>(indices.Count);
                for (int i = 0; i < indices.Count; i++) order.Add(i);
                order.Sort((a, b) =>
                {
                    int byKey = keys[b].CompareTo(keys[a]);
                    return byKey != 0 ? byKey : indices[a].CompareTo(indices[b]);
                });

                var result = new List<int>(order.Count);
                foreach (int i in order) result.Add(indices[i]);
                return result;
            }

            private int PickWeighted(Func<RoomKind, bool> kindFilter) => WeightedOrder(kindFilter)[0];

            private void Shuffle<T>(List<T> list)
            {
                for (int i = list.Count - 1; i > 0; i--)
                {
                    int j = _random.Next(i + 1);
                    T temp = list[i];
                    list[i] = list[j];
                    list[j] = temp;
                }
            }

            /// <summary>Breadth-first steps through the room graph.</summary>
            private int[] Distances(int from)
            {
                var distance = new int[_rooms.Count];
                for (int i = 0; i < distance.Length; i++) distance[i] = -1;

                var queue = new Queue<int>();
                distance[from] = 0;
                queue.Enqueue(from);

                while (queue.Count > 0)
                {
                    int room = queue.Dequeue();
                    foreach (int next in _neighbours[room])
                    {
                        if (distance[next] >= 0) continue;
                        distance[next] = distance[room] + 1;
                        queue.Enqueue(next);
                    }
                }
                return distance;
            }

            private int FindCenter()
            {
                int best = 0;
                int bestEccentricity = int.MaxValue;
                for (int room = 0; room < _rooms.Count; room++)
                {
                    int eccentricity = 0;
                    foreach (int d in Distances(room)) eccentricity = Math.Max(eccentricity, d);
                    if (eccentricity < bestEccentricity)
                    {
                        bestEccentricity = eccentricity;
                        best = room;
                    }
                }
                return best;
            }

            /// <summary>Returns null when the rooms do not offer enough chest or enemy spots.</summary>
            private LevelLayout BuildLayout(int exitRoom, int[] fromStart)
            {
                var tiles = new Dictionary<Cell, TileKind>();
                var min = new Cell(int.MaxValue, int.MaxValue);
                var max = new Cell(int.MinValue, int.MinValue);

                foreach (PlacedRoom room in _rooms)
                {
                    foreach (Cell local in room.Shape.OccupiedCells)
                    {
                        Cell cell = room.ToLevel(local);
                        TileKind tile = room.Shape.GetTile(local);
                        if (tile == TileKind.Door) tile = _connectedDoors.Contains(cell) ? TileKind.Floor : TileKind.Wall;
                        tiles[cell] = tile;

                        min = new Cell(Math.Min(min.X, cell.X), Math.Min(min.Y, cell.Y));
                        max = new Cell(Math.Max(max.X, cell.X), Math.Max(max.Y, cell.Y));
                    }
                }

                int center = FindCenter();
                int[] fromCenter = Distances(center);

                Cell playerStart = FindMarker(0, MarkerKind.PlayerStart);
                Cell exit = FindMarker(exitRoom, MarkerKind.Exit);

                var chestCandidates = CollectMarkers(MarkerKind.Chest, room => room != 0);
                if (chestCandidates.Count < _settings.ChestCount) return null;
                var chests = PickSpread(chestCandidates, _settings.ChestCount);

                var enemyCandidates = CollectMarkers(MarkerKind.Enemy,
                    room => room != 0 && fromStart[room] >= _settings.MinEnemyDistanceFromStart);
                if (enemyCandidates.Count < _settings.EnemyCount) return null;
                var enemies = PickSpread(enemyCandidates, _settings.EnemyCount);

                var decor = CollectMarkers(MarkerKind.Decor, room => true);

                return new LevelLayout(
                    _rooms, _connections, tiles,
                    startRoom: 0, exitRoom: exitRoom, centerRoom: center,
                    distanceFromStart: fromStart, distanceFromCenter: fromCenter,
                    playerStart: playerStart, exit: exit,
                    chests: chests, enemies: enemies, decor: decor,
                    min: min, max: max);
            }

            private Cell FindMarker(int room, MarkerKind kind)
            {
                foreach (Marker marker in _rooms[room].Shape.Markers)
                {
                    if (marker.Kind == kind) return _rooms[room].ToLevel(marker.Position);
                }
                throw new InvalidOperationException($"Room {_rooms[room].Template.Name} has no {kind} marker");
            }

            private List<LevelSpot> CollectMarkers(MarkerKind kind, Func<int, bool> roomFilter)
            {
                var spots = new List<LevelSpot>();
                foreach (PlacedRoom room in _rooms)
                {
                    if (!roomFilter(room.Index)) continue;
                    foreach (Marker marker in room.Shape.Markers)
                    {
                        if (marker.Kind == kind) spots.Add(new LevelSpot(room.ToLevel(marker.Position), room.Index));
                    }
                }
                return spots;
            }

            /// <summary>Random picks, at most one per room until every room got one.</summary>
            private List<LevelSpot> PickSpread(List<LevelSpot> candidates, int count)
            {
                Shuffle(candidates);

                var picked = new List<LevelSpot>();
                var usedRooms = new HashSet<int>();
                var leftovers = new List<LevelSpot>();

                foreach (LevelSpot spot in candidates)
                {
                    if (picked.Count >= count) break;
                    if (usedRooms.Add(spot.Room)) picked.Add(spot);
                    else leftovers.Add(spot);
                }

                foreach (LevelSpot spot in leftovers)
                {
                    if (picked.Count >= count) break;
                    picked.Add(spot);
                }

                return picked;
            }
        }
    }
}
