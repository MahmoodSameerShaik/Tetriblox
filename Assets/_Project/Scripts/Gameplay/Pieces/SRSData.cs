using System;
using System.Collections.Generic;

namespace Tetriblox.Gameplay.Pieces
{
    /// <summary>
    /// Implements the standard Tetris Super Rotation System (SRS) wall kick tables.
    /// Provides displacement offsets to resolve rotations when blocks overlap board edges or locked cells.
    /// </summary>
    public static class SRSData
    {
        // Direction transitions for rotation CW or CCW
        private static readonly Dictionary<string, Vector2I[]> NormalKicks = new()
        {
            // Format "FromState_ToState"
            ["0_1"] = new[] { new Vector2I(0, 0), new Vector2I(-1, 0), new Vector2I(-1, 1), new Vector2I(0, -2), new Vector2I(-1, -2) },
            ["1_0"] = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(1, -1), new Vector2I(0, 2), new Vector2I(1, 2) },
            ["1_2"] = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(1, -1), new Vector2I(0, 2), new Vector2I(1, 2) },
            ["2_1"] = new[] { new Vector2I(0, 0), new Vector2I(-1, 0), new Vector2I(-1, 1), new Vector2I(0, -2), new Vector2I(-1, -2) },
            ["2_3"] = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(1, 1), new Vector2I(0, -2), new Vector2I(1, -2) },
            ["3_2"] = new[] { new Vector2I(0, 0), new Vector2I(-1, 0), new Vector2I(-1, -1), new Vector2I(0, 2), new Vector2I(-1, 2) },
            ["3_0"] = new[] { new Vector2I(0, 0), new Vector2I(-1, 0), new Vector2I(-1, -1), new Vector2I(0, 2), new Vector2I(-1, 2) },
            ["0_3"] = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(1, 1), new Vector2I(0, -2), new Vector2I(1, -2) }
        };

        private static readonly Dictionary<string, Vector2I[]> IKicks = new()
        {
            ["0_1"] = new[] { new Vector2I(0, 0), new Vector2I(-2, 0), new Vector2I(1, 0), new Vector2I(-2, -1), new Vector2I(1, 2) },
            ["1_0"] = new[] { new Vector2I(0, 0), new Vector2I(2, 0), new Vector2I(-1, 0), new Vector2I(2, 1), new Vector2I(-1, -2) },
            ["1_2"] = new[] { new Vector2I(0, 0), new Vector2I(-1, 0), new Vector2I(2, 0), new Vector2I(-1, 2), new Vector2I(2, -1) },
            ["2_1"] = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(-2, 0), new Vector2I(1, -2), new Vector2I(-2, 1) },
            ["2_3"] = new[] { new Vector2I(0, 0), new Vector2I(2, 0), new Vector2I(-1, 0), new Vector2I(2, 1), new Vector2I(-1, -2) },
            ["3_2"] = new[] { new Vector2I(0, 0), new Vector2I(-2, 0), new Vector2I(1, 0), new Vector2I(-2, -1), new Vector2I(1, 2) },
            ["3_0"] = new[] { new Vector2I(0, 0), new Vector2I(1, 0), new Vector2I(-2, 0), new Vector2I(1, -2), new Vector2I(-2, 1) },
            ["0_3"] = new[] { new Vector2I(0, 0), new Vector2I(-1, 0), new Vector2I(2, 0), new Vector2I(-1, 2), new Vector2I(2, -1) }
        };

        /// <summary>
        /// Retrieves the list of five kick translation tests for a specific shape during a rotation change.
        /// </summary>
        /// <param name="type">The shape type.</param>
        /// <param name="from">The starting rotation state.</param>
        /// <param name="to">The destination rotation state.</param>
        /// <returns>An array of translation vectors to test in order.</returns>
        public static Vector2I[] GetKicks(TetrominoType type, RotationState from, RotationState to)
        {
            string key = $"{(int)from}_{(int)to}";
            if (type == TetrominoType.I)
            {
                if (IKicks.TryGetValue(key, out var kicks)) return kicks;
            }
            else if (type != TetrominoType.O)
            {
                if (NormalKicks.TryGetValue(key, out var kicks)) return kicks;
            }

            // O pieces do not rotate/kick (identity shift only)
            return new[] { Vector2I.Zero };
        }
    }
}
