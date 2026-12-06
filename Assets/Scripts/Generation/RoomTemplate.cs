using System;
using System.Collections.Generic;

namespace EscapeFromDungeon.Generation
{
    public enum RoomKind
    {
        Start,
        Room,
        Corridor,
        Exit,
        /// <summary>The floor's hub with the glowing tree. Generation grows outwards from it.</summary>
        Heart
    }

    public enum TileKind
    {
        /// <summary>Not part of any room (solid rock). Nothing is built here.</summary>
        Empty,
        Wall,
        Floor,
        /// <summary>Doorway cell. Becomes floor when connected, wall otherwise.</summary>
        Door
    }

    public enum MarkerKind
    {
        PlayerStart,
        Exit,
        Chest,
        Enemy,
        Decor,
        Tree
    }

    /// <summary>A doorway cell and the side it opens to.</summary>
    public readonly struct Doorway
    {
        public readonly Cell Position;
        public readonly Direction Facing;

        public Doorway(Cell position, Direction facing)
        {
            Position = position;
            Facing = facing;
        }
    }

    /// <summary>A spawn spot inside a room. Always stands on a floor cell.</summary>
    public readonly struct Marker
    {
        public readonly Cell Position;
        public readonly MarkerKind Kind;

        public Marker(Cell position, MarkerKind kind)
        {
            Position = position;
            Kind = kind;
        }
    }

    /// <summary>
    /// A room module the generator can place, in local coordinates (0,0 = bottom-left).
    /// Source-agnostic: built from a text layout today, could be baked from a prefab later.
    /// </summary>
    public sealed class RoomTemplate
    {
        private readonly TileKind[,] _tiles;

        public string Name { get; }
        public RoomKind Kind { get; }

        /// <summary>Relative chance to be picked among templates of the same kind.</summary>
        public float Weight { get; }

        /// <summary>How many times it may appear on one floor. 0 means unlimited.</summary>
        public int MaxPerFloor { get; }

        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<Doorway> Doorways { get; }
        public IReadOnlyList<Marker> Markers { get; }

        public RoomTemplate(string name, RoomKind kind, float weight, int maxPerFloor,
            TileKind[,] tiles, IReadOnlyList<Doorway> doorways, IReadOnlyList<Marker> markers)
        {
            if (weight <= 0f) throw new ArgumentOutOfRangeException(nameof(weight), "Weight must be positive");
            if (maxPerFloor < 0) throw new ArgumentOutOfRangeException(nameof(maxPerFloor));

            Name = name ?? throw new ArgumentNullException(nameof(name));
            Kind = kind;
            Weight = weight;
            MaxPerFloor = maxPerFloor;
            _tiles = tiles ?? throw new ArgumentNullException(nameof(tiles));
            Width = tiles.GetLength(0);
            Height = tiles.GetLength(1);
            Doorways = doorways ?? throw new ArgumentNullException(nameof(doorways));
            Markers = markers ?? throw new ArgumentNullException(nameof(markers));
        }

        /// <summary>Tile at a local cell; Empty outside the template.</summary>
        public TileKind GetTile(Cell cell)
        {
            if (cell.X < 0 || cell.Y < 0 || cell.X >= Width || cell.Y >= Height) return TileKind.Empty;
            return _tiles[cell.X, cell.Y];
        }

        public override string ToString() => $"{Name} ({Kind}, {Width}x{Height})";
    }
}
