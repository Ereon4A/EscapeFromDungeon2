using System.Collections.Generic;

namespace EscapeFromDungeon.Generation
{
    /// <summary>
    /// A room template turned clockwise by 0-3 quarter turns, in local coordinates.
    /// </summary>
    public sealed class RoomShape
    {
        private readonly TileKind[,] _tiles;

        public RoomTemplate Template { get; }

        /// <summary>Quarter turns clockwise (0-3).</summary>
        public int Rotation { get; }

        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<Doorway> Doorways { get; }
        public IReadOnlyList<Marker> Markers { get; }

        /// <summary>Every non-empty local cell. These are the cells the room takes on the level grid.</summary>
        public IReadOnlyList<Cell> OccupiedCells { get; }

        public RoomShape(RoomTemplate template, int rotation)
        {
            Template = template;
            Rotation = ((rotation % 4) + 4) % 4;

            bool swap = Rotation % 2 == 1;
            Width = swap ? template.Height : template.Width;
            Height = swap ? template.Width : template.Height;

            _tiles = new TileKind[Width, Height];
            var occupied = new List<Cell>();
            for (int y = 0; y < template.Height; y++)
            {
                for (int x = 0; x < template.Width; x++)
                {
                    var source = new Cell(x, y);
                    Cell target = Rotate(source);
                    TileKind tile = template.GetTile(source);
                    _tiles[target.X, target.Y] = tile;
                }
            }

            // Collected in a fixed order (row by row) so placement checks stay deterministic
            for (int y = 0; y < Height; y++)
            {
                for (int x = 0; x < Width; x++)
                {
                    if (_tiles[x, y] != TileKind.Empty) occupied.Add(new Cell(x, y));
                }
            }
            OccupiedCells = occupied;

            var doorways = new List<Doorway>(template.Doorways.Count);
            foreach (Doorway doorway in template.Doorways)
            {
                doorways.Add(new Doorway(Rotate(doorway.Position), doorway.Facing.RotateClockwise(Rotation)));
            }
            Doorways = doorways;

            var markers = new List<Marker>(template.Markers.Count);
            foreach (Marker marker in template.Markers)
            {
                markers.Add(new Marker(Rotate(marker.Position), marker.Kind));
            }
            Markers = markers;
        }

        /// <summary>Tile at a local cell of the rotated shape; Empty outside it.</summary>
        public TileKind GetTile(Cell cell)
        {
            if (cell.X < 0 || cell.Y < 0 || cell.X >= Width || cell.Y >= Height) return TileKind.Empty;
            return _tiles[cell.X, cell.Y];
        }

        /// <summary>Maps a cell of the unrotated template into this shape.</summary>
        public Cell Rotate(Cell cell)
        {
            int width = Template.Width;
            int height = Template.Height;
            int x = cell.X;
            int y = cell.Y;

            for (int i = 0; i < Rotation; i++)
            {
                // One clockwise quarter turn: west edge becomes north, north becomes east
                int newX = y;
                int newY = width - 1 - x;
                x = newX;
                y = newY;

                int oldWidth = width;
                width = height;
                height = oldWidth;
            }

            return new Cell(x, y);
        }
    }
}
