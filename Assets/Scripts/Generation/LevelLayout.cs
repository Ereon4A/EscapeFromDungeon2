using System.Collections.Generic;

namespace EscapeFromDungeon.Generation
{
    /// <summary>A room shape placed on the level grid.</summary>
    public sealed class PlacedRoom
    {
        public int Index { get; }
        public RoomShape Shape { get; }

        /// <summary>Level cell of the shape's local (0,0).</summary>
        public Cell Origin { get; }

        public RoomTemplate Template => Shape.Template;
        public RoomKind Kind => Shape.Template.Kind;

        public PlacedRoom(int index, RoomShape shape, Cell origin)
        {
            Index = index;
            Shape = shape;
            Origin = origin;
        }

        public Cell ToLevel(Cell local) => local + Origin;
    }

    /// <summary>Two rooms joined through a pair of neighbouring doorway cells.</summary>
    public readonly struct RoomConnection
    {
        public readonly int RoomA;
        public readonly int RoomB;
        public readonly Cell DoorA;
        public readonly Cell DoorB;

        public RoomConnection(int roomA, Cell doorA, int roomB, Cell doorB)
        {
            RoomA = roomA;
            DoorA = doorA;
            RoomB = roomB;
            DoorB = doorB;
        }
    }

    /// <summary>A spawn spot on the level grid, with the room it belongs to.</summary>
    public readonly struct LevelSpot
    {
        public readonly Cell Cell;
        public readonly int Room;

        public LevelSpot(Cell cell, int room)
        {
            Cell = cell;
            Room = room;
        }
    }

    /// <summary>
    /// Result of level generation: where every room is and what goes where.
    /// Pure data; LevelBuilder turns it into GameObjects.
    /// </summary>
    public sealed class LevelLayout
    {
        private readonly Dictionary<Cell, TileKind> _tiles;

        public IReadOnlyList<PlacedRoom> Rooms { get; }
        public IReadOnlyList<RoomConnection> Connections { get; }

        public int StartRoom { get; }
        public int ExitRoom { get; }

        /// <summary>
        /// The Heart room when the templates have one; otherwise the room in the middle of the room graph
        /// (smallest distance to the farthest room).
        /// </summary>
        public int CenterRoom { get; }

        /// <summary>Steps through the room graph from the start room, per room index.</summary>
        public IReadOnlyList<int> DistanceFromStart { get; }

        /// <summary>Steps through the room graph from the center room, per room index.</summary>
        public IReadOnlyList<int> DistanceFromCenter { get; }

        public Cell PlayerStart { get; }
        public Cell Exit { get; }

        /// <summary>Where the glowing tree stands, or null when the floor has no Heart room.</summary>
        public Cell? Tree { get; }

        public IReadOnlyList<LevelSpot> Chests { get; }
        public IReadOnlyList<LevelSpot> Enemies { get; }
        public IReadOnlyList<LevelSpot> Decor { get; }

        /// <summary>Which generation attempt produced this layout (0 = first). Useful when tuning templates.</summary>
        public int Attempt { get; internal set; }

        /// <summary>Inclusive bounds of all rooms.</summary>
        public Cell Min { get; }
        public Cell Max { get; }

        internal LevelLayout(
            IReadOnlyList<PlacedRoom> rooms,
            IReadOnlyList<RoomConnection> connections,
            Dictionary<Cell, TileKind> tiles,
            int startRoom, int exitRoom, int centerRoom,
            IReadOnlyList<int> distanceFromStart, IReadOnlyList<int> distanceFromCenter,
            Cell playerStart, Cell exit, Cell? tree,
            IReadOnlyList<LevelSpot> chests, IReadOnlyList<LevelSpot> enemies, IReadOnlyList<LevelSpot> decor,
            Cell min, Cell max)
        {
            Rooms = rooms;
            Connections = connections;
            _tiles = tiles;
            StartRoom = startRoom;
            ExitRoom = exitRoom;
            CenterRoom = centerRoom;
            DistanceFromStart = distanceFromStart;
            DistanceFromCenter = distanceFromCenter;
            PlayerStart = playerStart;
            Exit = exit;
            Tree = tree;
            Chests = chests;
            Enemies = enemies;
            Decor = decor;
            Min = min;
            Max = max;
        }

        /// <summary>
        /// Final tile at a level cell: Empty, Wall or Floor.
        /// Connected doorways are Floor, unused doorways are Wall.
        /// </summary>
        public TileKind GetTile(Cell cell) => _tiles.TryGetValue(cell, out TileKind tile) ? tile : TileKind.Empty;
    }
}
