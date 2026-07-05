using System.Collections.Generic;

namespace Tetriblox.Gameplay.Pieces
{
    /// <summary>
    /// Static database defining local block coordinates for all Tetromino shapes across all 4 rotation states.
    /// Follows the SRS standard placement rules.
    /// </summary>
    public static class TetrominoData
    {
        private static readonly Dictionary<TetrominoType, Vector2I[][]> Shapes = new()
        {
            [TetrominoType.I] = new[]
            {
                // Spawn (0)
                new[] { new Vector2I(0, 2), new Vector2I(1, 2), new Vector2I(2, 2), new Vector2I(3, 2) },
                // Clockwise (90)
                new[] { new Vector2I(2, 3), new Vector2I(2, 2), new Vector2I(2, 1), new Vector2I(2, 0) },
                // Double (180)
                new[] { new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(2, 1), new Vector2I(3, 1) },
                // CounterClockwise (270)
                new[] { new Vector2I(1, 3), new Vector2I(1, 2), new Vector2I(1, 1), new Vector2I(1, 0) }
            },
            [TetrominoType.O] = new[]
            {
                // O piece has identical positions across all rotations under SRS
                new[] { new Vector2I(1, 2), new Vector2I(2, 2), new Vector2I(1, 1), new Vector2I(2, 1) },
                new[] { new Vector2I(1, 2), new Vector2I(2, 2), new Vector2I(1, 1), new Vector2I(2, 1) },
                new[] { new Vector2I(1, 2), new Vector2I(2, 2), new Vector2I(1, 1), new Vector2I(2, 1) },
                new[] { new Vector2I(1, 2), new Vector2I(2, 2), new Vector2I(1, 1), new Vector2I(2, 1) }
            },
            [TetrominoType.T] = new[]
            {
                // Spawn (0)
                new[] { new Vector2I(1, 2), new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(2, 1) },
                // Clockwise (90)
                new[] { new Vector2I(1, 2), new Vector2I(1, 1), new Vector2I(2, 1), new Vector2I(1, 0) },
                // Double (180)
                new[] { new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(2, 1), new Vector2I(1, 0) },
                // CounterClockwise (270)
                new[] { new Vector2I(1, 2), new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(1, 0) }
            },
            [TetrominoType.S] = new[]
            {
                // Spawn (0)
                new[] { new Vector2I(1, 2), new Vector2I(2, 2), new Vector2I(0, 1), new Vector2I(1, 1) },
                // Clockwise (90)
                new[] { new Vector2I(1, 2), new Vector2I(1, 1), new Vector2I(2, 1), new Vector2I(2, 0) },
                // Double (180)
                new[] { new Vector2I(1, 1), new Vector2I(2, 1), new Vector2I(0, 0), new Vector2I(1, 0) },
                // CounterClockwise (270)
                new[] { new Vector2I(0, 2), new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(1, 0) }
            },
            [TetrominoType.Z] = new[]
            {
                // Spawn (0)
                new[] { new Vector2I(0, 2), new Vector2I(1, 2), new Vector2I(1, 1), new Vector2I(2, 1) },
                // Clockwise (90)
                new[] { new Vector2I(2, 2), new Vector2I(1, 1), new Vector2I(2, 1), new Vector2I(1, 0) },
                // Double (180)
                new[] { new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(1, 0), new Vector2I(2, 0) },
                // CounterClockwise (270)
                new[] { new Vector2I(1, 2), new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(0, 0) }
            },
            [TetrominoType.J] = new[]
            {
                // Spawn (0)
                new[] { new Vector2I(0, 2), new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(2, 1) },
                // Clockwise (90)
                new[] { new Vector2I(1, 2), new Vector2I(2, 2), new Vector2I(1, 1), new Vector2I(1, 0) },
                // Double (180)
                new[] { new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(2, 1), new Vector2I(2, 0) },
                // CounterClockwise (270)
                new[] { new Vector2I(1, 2), new Vector2I(1, 1), new Vector2I(0, 0), new Vector2I(1, 0) }
            },
            [TetrominoType.L] = new[]
            {
                // Spawn (0)
                new[] { new Vector2I(2, 2), new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(2, 1) },
                // Clockwise (90)
                new[] { new Vector2I(1, 2), new Vector2I(1, 1), new Vector2I(1, 0), new Vector2I(2, 0) },
                // Double (180)
                new[] { new Vector2I(0, 1), new Vector2I(1, 1), new Vector2I(2, 1), new Vector2I(0, 0) },
                // CounterClockwise (270)
                new[] { new Vector2I(0, 2), new Vector2I(1, 2), new Vector2I(1, 1), new Vector2I(1, 0) }
            }
        };

        /// <summary>
        /// Retrieves the local offsets of the 4 block components of a piece given its type and active rotation state.
        /// </summary>
        public static Vector2I[] GetBlocks(TetrominoType type, RotationState rotation)
        {
            return Shapes[type][(int)rotation];
        }
    }
}
