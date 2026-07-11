using System;

namespace Tetriblox.Gameplay
{
    /// <summary>
    /// A decoupled 2D integer vector representation for board grid coordinates.
    /// Free of Unity Engine dependencies to enable pure C# unit testing.
    /// </summary>
    [Serializable]
    public struct Vector2I : IEquatable<Vector2I>
    {
        public int X;
        public int Y;

        public Vector2I(int x, int y)
        {
            X = x;
            Y = y;
        }

        public static Vector2I Zero => new(0, 0);
        public static Vector2I Up => new(0, 1);
        public static Vector2I Down => new(0, -1);
        public static Vector2I Left => new(-1, 0);
        public static Vector2I Right => new(1, 0);

        public static Vector2I operator +(Vector2I a, Vector2I b) => new(a.X + b.X, a.Y + b.Y);
        public static Vector2I operator -(Vector2I a, Vector2I b) => new(a.X - b.X, a.Y - b.Y);
        public static bool operator ==(Vector2I a, Vector2I b) => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(Vector2I a, Vector2I b) => !(a == b);

        public override bool Equals(object? obj) => obj is Vector2I other && Equals(other);
        public bool Equals(Vector2I other) => X == other.X && Y == other.Y;
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"({X}, {Y})";
    }
}
