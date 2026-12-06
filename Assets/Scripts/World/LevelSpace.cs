using System;
using System.Numerics;
using EscapeFromDungeon.Generation;

namespace EscapeFromDungeon.World
{
    /// <summary>Where the camera has to be to show the whole level on the map.</summary>
    public readonly struct MapFrame
    {
        /// <summary>World X and Z of the level's middle.</summary>
        public readonly float CenterX;
        public readonly float CenterZ;
        public readonly float OrthographicSize;

        public MapFrame(float centerX, float centerZ, float orthographicSize)
        {
            CenterX = centerX;
            CenterZ = centerZ;
            OrthographicSize = orthographicSize;
        }
    }

    /// <summary>
    /// Maps the generator's grid to world space. Cell (x, y) covers
    /// [x * CellSize, (x + 1) * CellSize] on world X and the same range of y on world Z.
    /// Plain C# (System.Numerics) so it is tested without a scene.
    /// </summary>
    public sealed class LevelSpace
    {
        public float CellSize { get; }
        public float WallHeight { get; }

        public LevelSpace(float cellSize, float wallHeight)
        {
            if (cellSize <= 0f) throw new ArgumentOutOfRangeException(nameof(cellSize), "Cell size must be positive");
            if (wallHeight <= 0f) throw new ArgumentOutOfRangeException(nameof(wallHeight), "Wall height must be positive");

            CellSize = cellSize;
            WallHeight = wallHeight;
        }

        public Vector3 CellCenter(Cell cell, float height = 0f) =>
            new Vector3((cell.X + 0.5f) * CellSize, height, (cell.Y + 0.5f) * CellSize);

        /// <summary>
        /// Sum of the directions to the non-floor neighbours of a cell, as (X = east, Y = north).
        /// Points into a corner when two walls meet; zero in the open or between two opposite walls.
        /// </summary>
        public static Vector2 WallPull(LevelLayout layout, Cell cell)
        {
            Vector2 pull = Vector2.Zero;
            for (int d = 0; d < 4; d++)
            {
                var direction = (Direction)d;
                if (layout.GetTile(cell.Step(direction)) == TileKind.Floor) continue;

                Cell offset = direction.Offset();
                pull += new Vector2(offset.X, offset.Y);
            }

            return pull;
        }

        /// <summary>
        /// Top-down orthographic frame that fits the cells from min to max (inclusive)
        /// into a view with the given aspect (width / height), plus a margin in metres.
        /// </summary>
        public MapFrame FitMap(Cell min, Cell max, float aspect, float margin)
        {
            if (aspect <= 0f) throw new ArgumentOutOfRangeException(nameof(aspect), "Aspect must be positive");

            float width = (max.X - min.X + 1) * CellSize;
            float depth = (max.Y - min.Y + 1) * CellSize;

            float size = Math.Max(depth / 2f, width / 2f / aspect) + margin;
            return new MapFrame(min.X * CellSize + width / 2f, min.Y * CellSize + depth / 2f, size);
        }
    }
}
