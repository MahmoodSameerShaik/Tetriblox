using System;

namespace Tetriblox.Gameplay.Board
{
    /// <summary>
    /// Configurable dimensions and parameters defining grid size and piece entry positions.
    /// Supports levels with dynamic board dimensions.
    /// </summary>
    [Serializable]
    public struct BoardConfiguration
    {
        /// <summary>
        /// Total number of columns.
        /// </summary>
        public int Width;

        /// <summary>
        /// Height of the visible grid area.
        /// </summary>
        public int Height;

        /// <summary>
        /// Buffer rows extending above the visible height to allow piece rotations and spawns.
        /// </summary>
        public int HiddenRows;

        /// <summary>
        /// The cell coordinate where incoming pieces are spawned.
        /// </summary>
        public Vector2I SpawnPosition;

        /// <summary>
        /// Gets the total calculated grid height including visible and hidden rows.
        /// </summary>
        public readonly int TotalHeight => Height + HiddenRows;

        /// <summary>
        /// Creates a standard 10x20 Tetris board configuration.
        /// </summary>
        public static BoardConfiguration Default => new()
        {
            Width = 10,
            Height = 20,
            HiddenRows = 20, // Standard Tetris holds 20 hidden rows (40 total rows)
            SpawnPosition = new Vector2I(4, 20)
        };
    }
}
