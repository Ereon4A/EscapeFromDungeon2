using System;

namespace EscapeFromDungeon.Generation
{
    /// <summary>
    /// Position on the level grid. X grows to the east, Y grows to the north.
    /// Plain struct instead of Vector2Int so the generator has no engine dependency.
    /// </summary>
    public readonly struct Cell : IEquatable<Cell>
    {
        public readonly int X;
        public readonly int Y;

        public Cell(int x, int y)
        {
            X = x;
            Y = y;
        }

        public Cell Step(Direction direction) => this + direction.Offset();

        public static Cell operator +(Cell a, Cell b) => new Cell(a.X + b.X, a.Y + b.Y);
        public static Cell operator -(Cell a, Cell b) => new Cell(a.X - b.X, a.Y - b.Y);
        public static bool operator ==(Cell a, Cell b) => a.Equals(b);
        public static bool operator !=(Cell a, Cell b) => !a.Equals(b);

        public bool Equals(Cell other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is Cell other && Equals(other);
        public override int GetHashCode() => unchecked(X * 73856093 ^ Y * 19349663);
        public override string ToString() => $"({X}, {Y})";
    }

    public enum Direction
    {
        North = 0,
        East = 1,
        South = 2,
        West = 3
    }

    public static class DirectionExtensions
    {
        public static Direction Opposite(this Direction direction) => (Direction)(((int)direction + 2) % 4);

        /// <summary>Rotates clockwise by the given number of quarter turns.</summary>
        public static Direction RotateClockwise(this Direction direction, int quarterTurns) =>
            (Direction)(((int)direction + quarterTurns % 4 + 4) % 4);

        public static Cell Offset(this Direction direction)
        {
            switch (direction)
            {
                case Direction.North: return new Cell(0, 1);
                case Direction.East: return new Cell(1, 0);
                case Direction.South: return new Cell(0, -1);
                case Direction.West: return new Cell(-1, 0);
                default: throw new ArgumentOutOfRangeException(nameof(direction), direction, null);
            }
        }
    }
}
