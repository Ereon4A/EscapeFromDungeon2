using System;
using System.Collections.Generic;

namespace EscapeFromDungeon.Generation
{
    /// <summary>Tunable inputs of level generation.</summary>
    public sealed class GenerationSettings
    {
        public IReadOnlyList<RoomTemplate> Templates { get; set; } = Array.Empty<RoomTemplate>();

        /// <summary>
        /// Number of modules grown on a floor: heart, start, exit and corridors included.
        /// Loop corridors come on top (at most LoopCount).
        /// </summary>
        public int MinRooms { get; set; } = 12;
        public int MaxRooms { get; set; } = 20;

        public int ChestCount { get; set; } = 4;
        public int EnemyCount { get; set; } = 1;

        /// <summary>Enemies only spawn in rooms at least this many steps away from the start room.</summary>
        public int MinEnemyDistanceFromStart { get; set; } = 2;

        /// <summary>How many extra connections to add so the floor has circuits instead of only dead ends.</summary>
        public int LoopCount { get; set; } = 4;

        /// <summary>A loop only joins rooms at least this many steps apart, so it is a real alternative route.</summary>
        public int MinLoopDistance { get; set; } = 4;

        /// <summary>Longest corridor (in floor cells) a loop may dig between two doorways.</summary>
        public int MaxLoopCorridorLength { get; set; } = 20;

        /// <summary>At most this many corridor modules in a row. 0 = no limit.</summary>
        public int MaxCorridorChain { get; set; } = 2;

        /// <summary>
        /// How strongly growth prefers doorways near the root room: that many extra doorways are drawn
        /// and the closest one wins. 0 = any doorway, higher = rounder, denser floors.
        /// </summary>
        public int Compactness { get; set; } = 2;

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
    /// 1. Place the root at the origin: the Heart room if there is a Heart template, else the Start room.
    /// 2. Repeatedly take an open doorway (preferring ones near the root) and attach a Room/Corridor
    ///    template (weighted pick, any rotation) whose doorway faces back; skip it if it overlaps
    ///    or would make the corridor chain too long.
    ///    With a Heart, the Start room is attached partway through at the doorway farthest from the Heart.
    /// 3. Add loops: join pairs of open doorways with a corridor dug through free space,
    ///    preferring pairs that are far apart in the room graph.
    /// 4. Attach the Exit room at the open doorway farthest from the start.
    /// 5. Unused doorways become walls. Pick chest, enemy and decor spots from the markers.
    /// If a layout does not meet the rules, retry with a seed derived from the original one.
    /// </summary>
    public sealed class LevelGenerator
    {
        /// <summary>Name prefix of the straight corridors generated for loops.</summary>
        public const string LoopCorridorPrefix = "LoopCorridor";

        public LevelLayout Generate(int seed, GenerationSettings settings)
        {
            Validate(settings);

            var shapes = new List<RoomShape[]>(settings.Templates.Count);
            foreach (RoomTemplate template in settings.Templates)
            {
                shapes.Add(AllRotations(template));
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

        private static RoomShape[] AllRotations(RoomTemplate template) => new[]
        {
            new RoomShape(template, 0), new RoomShape(template, 1),
            new RoomShape(template, 2), new RoomShape(template, 3)
        };

        private static void Validate(GenerationSettings settings)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (settings.Templates == null) throw new ArgumentException("Templates are not set", nameof(settings));
            if (settings.MinRooms < 2) throw new ArgumentException("MinRooms must be at least 2 (start and exit)", nameof(settings));
            if (settings.MaxRooms < settings.MinRooms) throw new ArgumentException("MaxRooms is less than MinRooms", nameof(settings));
            if (settings.MaxAttempts < 1) throw new ArgumentException("MaxAttempts must be positive", nameof(settings));
            if (settings.LoopCount < 0) throw new ArgumentException("LoopCount must not be negative", nameof(settings));
            if (settings.MaxCorridorChain < 0) throw new ArgumentException("MaxCorridorChain must not be negative", nameof(settings));
            if (settings.Compactness < 0) throw new ArgumentException("Compactness must not be negative", nameof(settings));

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
            private readonly List<int> _corridorChain = new List<int>();
            private readonly List<List<int>> _neighbours = new List<List<int>>();
            private readonly List<RoomConnection> _connections = new List<RoomConnection>();
            private readonly HashSet<Cell> _occupied = new HashSet<Cell>();
            private readonly HashSet<Cell> _connectedDoors = new HashSet<Cell>();
            private readonly int[] _useCount;

            // Unconnected doorways: still to grow from, and ones nothing fitted at
            private readonly List<OpenDoor> _open = new List<OpenDoor>();
            private readonly List<OpenDoor> _failed = new List<OpenDoor>();

            private int _startRoom = -1;
            private bool _hasHeart;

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

                _hasHeart = HasTemplate(RoomKind.Heart);
                RoomKind rootKind = _hasHeart ? RoomKind.Heart : RoomKind.Start;
                int root = PickWeighted(kind => kind == rootKind);
                PlaceTemplate(root, _random.Next(4), new Cell(0, 0));
                if (!_hasHeart) _startRoom = 0;
                AddDoors(0, skipDoor: -1);

                int target = _random.Next(_settings.MinRooms, _settings.MaxRooms + 1);

                if (_hasHeart)
                {
                    // Grow most of the floor first, so the start lands on its outskirts, far from the heart
                    Grow(Math.Max(1, (target - 2) * 2 / 3));
                    if (!TryAttachAtFarthest(0, RoomKind.Start, out _startRoom)) return false;
                }

                // Keep one slot for the exit
                Grow(target - 1);
                if (_rooms.Count < _settings.MinRooms - 1) return false;

                AddLoops();

                if (!TryAttachAtFarthest(_startRoom, RoomKind.Exit, out int exitRoom)) return false;

                // The exit must be the farthest room; if the far doorways had no space for it, retry
                int[] fromStart = Distances(_startRoom);
                for (int room = 0; room < _rooms.Count; room++)
                {
                    if (fromStart[room] > fromStart[exitRoom]) return false;
                }

                layout = BuildLayout(exitRoom, fromStart);
                return layout != null;
            }

            private bool HasTemplate(RoomKind kind)
            {
                foreach (RoomTemplate template in _settings.Templates)
                {
                    if (template.Kind == kind) return true;
                }
                return false;
            }

            private void Grow(int roomLimit)
            {
                while (_rooms.Count < roomLimit && _open.Count > 0)
                {
                    int pick = PickDoorIndex();
                    OpenDoor door = _open[pick];
                    _open.RemoveAt(pick);

                    bool corridorAllowed = _settings.MaxCorridorChain == 0 ||
                                           _corridorChain[door.Room] < _settings.MaxCorridorChain;
                    Func<RoomKind, bool> filter = kind =>
                        kind == RoomKind.Room || (kind == RoomKind.Corridor && corridorAllowed);

                    if (TryAttach(door, filter, out int newRoom, out int usedDoor))
                        AddDoors(newRoom, usedDoor);
                    else
                        _failed.Add(door);
                }
            }

            /// <summary>Random open doorway; with Compactness, the closest to the root out of a few draws.</summary>
            private int PickDoorIndex()
            {
                int best = _random.Next(_open.Count);
                long bestDistance = DistanceToRootSquared(_open[best]);

                for (int i = 0; i < _settings.Compactness; i++)
                {
                    int candidate = _random.Next(_open.Count);
                    long distance = DistanceToRootSquared(_open[candidate]);
                    if (distance < bestDistance)
                    {
                        best = candidate;
                        bestDistance = distance;
                    }
                }

                return best;
            }

            private long DistanceToRootSquared(OpenDoor door)
            {
                Cell cell = DoorCell(door);
                PlacedRoom root = _rooms[0];
                // Doubled coordinates, so the middle of an even-sized root stays an integer
                long dx = 2L * cell.X - (2L * root.Origin.X + root.Shape.Width - 1);
                long dy = 2L * cell.Y - (2L * root.Origin.Y + root.Shape.Height - 1);
                return dx * dx + dy * dy;
            }

            /// <summary>
            /// Attaches a room of the given kind at the open doorway farthest (in room steps) from a room.
            /// The used doorway leaves the open lists; the new room's other doorways join them.
            /// </summary>
            private bool TryAttachAtFarthest(int fromRoom, RoomKind kind, out int newRoom)
            {
                int[] distance = Distances(fromRoom);

                var candidates = new List<OpenDoor>(_open.Count + _failed.Count);
                candidates.AddRange(_open);
                candidates.AddRange(_failed);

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
                    if (!TryAttach(door, k => k == kind, out newRoom, out int usedDoor)) continue;

                    RemoveDoor(door);
                    AddDoors(newRoom, usedDoor);
                    return true;
                }

                newRoom = -1;
                return false;
            }

            private void RemoveDoor(OpenDoor door)
            {
                Predicate<OpenDoor> same = d => d.Room == door.Room && d.Door == door.Door;
                _open.RemoveAll(same);
                _failed.RemoveAll(same);
            }

            private bool TryAttach(OpenDoor open, Func<RoomKind, bool> kindFilter, out int newRoom, out int usedDoor)
            {
                newRoom = -1;
                usedDoor = -1;

                Cell doorCell = DoorCell(open);
                Direction facing = Facing(open);
                Cell targetCell = doorCell.Step(facing);
                if (_occupied.Contains(targetCell)) return false;

                Direction needed = facing.Opposite();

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

                        newRoom = PlaceTemplate(template, rotation, origin);
                        usedDoor = door;
                        if (shape.Template.Kind == RoomKind.Corridor)
                            _corridorChain[newRoom] = _corridorChain[open.Room] + 1;
                        Connect(open.Room, doorCell, newRoom, targetCell);
                        return true;
                    }
                }

                return false;
            }

            /// <summary>
            /// Joins pairs of still-open doorways: directly when they touch, otherwise with a corridor
            /// dug along the shortest free path. Each round takes the pair farthest apart in the room
            /// graph, so every loop is a real alternative route rather than a shortcut next door.
            /// </summary>
            private void AddLoops()
            {
                for (int loop = 0; loop < _settings.LoopCount; loop++)
                {
                    if (!TryAddLoop()) return;
                }
            }

            private bool TryAddLoop()
            {
                var doors = new List<OpenDoor>(_open.Count + _failed.Count);
                doors.AddRange(_open);
                doors.AddRange(_failed);
                doors.Sort((a, b) =>
                {
                    int byRoom = a.Room.CompareTo(b.Room);
                    return byRoom != 0 ? byRoom : a.Door.CompareTo(b.Door);
                });

                var distances = new Dictionary<int, int[]>();
                var pairs = new List<(OpenDoor a, OpenDoor b, int graphDistance, int cellDistance)>();
                int maxCellDistance = _settings.MaxLoopCorridorLength + 3;

                for (int i = 0; i < doors.Count; i++)
                {
                    for (int j = i + 1; j < doors.Count; j++)
                    {
                        OpenDoor a = doors[i], b = doors[j];
                        if (a.Room == b.Room) continue;

                        Cell cellA = DoorCell(a), cellB = DoorCell(b);
                        int cellDistance = Math.Abs(cellA.X - cellB.X) + Math.Abs(cellA.Y - cellB.Y);
                        if (cellDistance > maxCellDistance) continue;

                        if (!distances.TryGetValue(a.Room, out int[] fromA))
                        {
                            fromA = Distances(a.Room);
                            distances[a.Room] = fromA;
                        }

                        if (fromA[b.Room] >= _settings.MinLoopDistance) pairs.Add((a, b, fromA[b.Room], cellDistance));
                    }
                }

                // Farthest apart in the graph first, then the shortest corridor; the rest of the
                // order comes from the sorted door list, so the result is deterministic
                var order = new List<int>(pairs.Count);
                for (int i = 0; i < pairs.Count; i++) order.Add(i);
                order.Sort((x, y) =>
                {
                    int byGraph = pairs[y].graphDistance.CompareTo(pairs[x].graphDistance);
                    if (byGraph != 0) return byGraph;
                    int byCells = pairs[x].cellDistance.CompareTo(pairs[y].cellDistance);
                    return byCells != 0 ? byCells : x.CompareTo(y);
                });

                foreach (int index in order)
                {
                    if (TryBridge(pairs[index].a, pairs[index].b)) return true;
                }

                return false;
            }

            private bool TryBridge(OpenDoor a, OpenDoor b)
            {
                Cell doorA = DoorCell(a), doorB = DoorCell(b);
                Direction facingA = Facing(a), facingB = Facing(b);

                if (doorA.Step(facingA) == doorB && facingB == facingA.Opposite())
                {
                    RemoveDoor(a);
                    RemoveDoor(b);
                    Connect(a.Room, doorA, b.Room, doorB);
                    return true;
                }

                // The corridor gets its own doorway cell in front of each room doorway,
                // and its floor starts straight ahead of those
                Cell entryA = doorA.Step(facingA), entryB = doorB.Step(facingB);
                Cell firstFloor = entryA.Step(facingA), lastFloor = entryB.Step(facingB);
                if (_occupied.Contains(entryA) || _occupied.Contains(entryB)) return false;

                List<Cell> path = FindCorridorPath(firstFloor, lastFloor, entryA, entryB);
                if (path == null) return false;

                RoomShape shape = CarveCorridor(path, entryA, facingA.Opposite(), entryB, facingB.Opposite(), out Cell origin);
                if (!Fits(shape, origin)) return false;

                RemoveDoor(a);
                RemoveDoor(b);
                int corridor = PlaceShape(shape, origin, template: -1);
                Connect(a.Room, doorA, corridor, entryA);
                Connect(corridor, entryB, b.Room, doorB);
                return true;
            }

            /// <summary>
            /// Shortest 4-connected path of floor cells from one end to the other, at most
            /// MaxLoopCorridorLength long, where every cell has free space all around for walls.
            /// </summary>
            private List<Cell> FindCorridorPath(Cell from, Cell to, Cell entryA, Cell entryB)
            {
                if (!HasRoomForFloor(from, entryA, entryB) || !HasRoomForFloor(to, entryA, entryB)) return null;

                var previous = new Dictionary<Cell, Cell> { [from] = from };
                var frontier = new List<Cell> { from };

                for (int length = 1; length <= _settings.MaxLoopCorridorLength && frontier.Count > 0; length++)
                {
                    var next = new List<Cell>();
                    foreach (Cell cell in frontier)
                    {
                        if (cell == to)
                        {
                            var path = new List<Cell>();
                            for (Cell step = to; step != from; step = previous[step]) path.Add(step);
                            path.Add(from);
                            path.Reverse();
                            return path;
                        }

                        // Fixed direction order keeps the path, and so the layout, deterministic
                        for (int d = 0; d < 4; d++)
                        {
                            Cell neighbour = cell.Step((Direction)d);
                            if (previous.ContainsKey(neighbour) || !HasRoomForFloor(neighbour, entryA, entryB)) continue;
                            previous[neighbour] = cell;
                            next.Add(neighbour);
                        }
                    }
                    frontier = next;
                }

                return null;
            }

            /// <summary>A corridor floor cell needs itself and its 8 neighbours free (the corridor's own doorways aside).</summary>
            private bool HasRoomForFloor(Cell cell, Cell entryA, Cell entryB)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        var around = new Cell(cell.X + dx, cell.Y + dy);
                        if (around == entryA || around == entryB) continue;
                        if (_occupied.Contains(around)) return false;
                    }
                }
                return true;
            }

            /// <summary>Turns a floor path into a corridor module: doorways at both ends, walls all around.</summary>
            private static RoomShape CarveCorridor(List<Cell> path, Cell entryA, Direction facingA,
                Cell entryB, Direction facingB, out Cell origin)
            {
                var cells = new Dictionary<Cell, TileKind>();
                foreach (Cell floor in path)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            cells[new Cell(floor.X + dx, floor.Y + dy)] = TileKind.Wall;
                        }
                    }
                }
                foreach (Cell floor in path) cells[floor] = TileKind.Floor;
                cells[entryA] = TileKind.Door;
                cells[entryB] = TileKind.Door;

                int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
                foreach (Cell cell in cells.Keys)
                {
                    minX = Math.Min(minX, cell.X);
                    minY = Math.Min(minY, cell.Y);
                    maxX = Math.Max(maxX, cell.X);
                    maxY = Math.Max(maxY, cell.Y);
                }

                origin = new Cell(minX, minY);
                var tiles = new TileKind[maxX - minX + 1, maxY - minY + 1];
                foreach (KeyValuePair<Cell, TileKind> pair in cells)
                {
                    tiles[pair.Key.X - minX, pair.Key.Y - minY] = pair.Value;
                }

                var doorways = new[]
                {
                    new Doorway(entryA - origin, facingA),
                    new Doorway(entryB - origin, facingB)
                };

                var template = new RoomTemplate(LoopCorridorPrefix, RoomKind.Corridor, 1f, 0,
                    tiles, doorways, Array.Empty<Marker>());
                return new RoomShape(template, 0);
            }

            private Cell DoorCell(OpenDoor door) =>
                _rooms[door.Room].ToLevel(_rooms[door.Room].Shape.Doorways[door.Door].Position);

            private Direction Facing(OpenDoor door) => _rooms[door.Room].Shape.Doorways[door.Door].Facing;

            private bool Fits(RoomShape shape, Cell origin)
            {
                foreach (Cell cell in shape.OccupiedCells)
                {
                    if (_occupied.Contains(cell + origin)) return false;
                }
                return true;
            }

            private int PlaceTemplate(int template, int rotation, Cell origin) =>
                PlaceShape(_shapes[template][rotation], origin, template);

            /// <param name="template">Index into the settings' templates, or -1 for a generated loop corridor.</param>
            private int PlaceShape(RoomShape shape, Cell origin, int template)
            {
                int index = _rooms.Count;
                _rooms.Add(new PlacedRoom(index, shape, origin));
                _corridorChain.Add(0);
                _neighbours.Add(new List<int>());
                if (template >= 0) _useCount[template]++;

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

            private void AddDoors(int room, int skipDoor)
            {
                int count = _rooms[room].Shape.Doorways.Count;
                for (int i = 0; i < count; i++)
                {
                    if (i != skipDoor) _open.Add(new OpenDoor(room, i));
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

                // The heart is the center by design; without one, take the middle of the room graph
                int center = _hasHeart ? 0 : FindCenter();
                int[] fromCenter = Distances(center);

                Cell playerStart = FindMarker(_startRoom, MarkerKind.PlayerStart);
                Cell exit = FindMarker(exitRoom, MarkerKind.Exit);
                Cell? tree = _hasHeart ? FindMarker(0, MarkerKind.Tree) : (Cell?)null;

                int startRoom = _startRoom;
                // Chests stand in rooms, not corridors, and lean towards deep rooms and dead ends,
                // so loot is a reason to explore and split up
                var chestCandidates = CollectMarkers(MarkerKind.Chest,
                    room => room != startRoom && _rooms[room].Kind != RoomKind.Corridor);
                if (chestCandidates.Count < _settings.ChestCount) return null;
                var chests = PickSpread(chestCandidates, _settings.ChestCount,
                    room => (1.0 + fromStart[room]) * (_neighbours[room].Count == 1 ? 2.0 : 1.0));

                var enemyCandidates = CollectMarkers(MarkerKind.Enemy,
                    room => room != startRoom && fromStart[room] >= _settings.MinEnemyDistanceFromStart);
                if (enemyCandidates.Count < _settings.EnemyCount) return null;
                var enemies = PickSpread(enemyCandidates, _settings.EnemyCount, room => 1.0);

                var decor = CollectMarkers(MarkerKind.Decor, room => true);

                return new LevelLayout(
                    _rooms, _connections, tiles,
                    startRoom: _startRoom, exitRoom: exitRoom, centerRoom: center,
                    distanceFromStart: fromStart, distanceFromCenter: fromCenter,
                    playerStart: playerStart, exit: exit, tree: tree,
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

            /// <summary>Weighted random picks, at most one per room until every room got one.</summary>
            private List<LevelSpot> PickSpread(List<LevelSpot> candidates, int count, Func<int, double> roomWeight)
            {
                // Efraimidis-Spirakis weighted shuffle; candidates come in room order, so ties stay deterministic
                var keys = new double[candidates.Count];
                for (int i = 0; i < candidates.Count; i++)
                {
                    keys[i] = Math.Pow(_random.NextDouble(), 1.0 / roomWeight(candidates[i].Room));
                }

                var order = new List<int>(candidates.Count);
                for (int i = 0; i < candidates.Count; i++) order.Add(i);
                order.Sort((a, b) =>
                {
                    int byKey = keys[b].CompareTo(keys[a]);
                    return byKey != 0 ? byKey : a.CompareTo(b);
                });

                var shuffled = new List<LevelSpot>(candidates.Count);
                foreach (int i in order) shuffled.Add(candidates[i]);
                candidates = shuffled;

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
