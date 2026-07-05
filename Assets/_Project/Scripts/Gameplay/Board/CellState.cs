using System;

namespace Tetriblox.Gameplay.Board
{
    /// <summary>
    /// Represents the contents and type of a single cell in the gameplay grid.
    /// Supports normal locked blocks and complex obstacles.
    /// </summary>
    [Serializable]
    public struct CellState : IEquatable<CellState>
    {
        public bool IsOccupied;
        
        /// <summary>
        /// If not null, represents an active obstacle type (e.g. "IceBlock", "SteelBlock").
        /// </summary>
        public string? ObstacleType;

        /// <summary>
        /// Health/integrity value for breakable blocks. Defaults to 0 or 1 for indestructible ones.
        /// </summary>
        public int Integrity;

        /// <summary>
        /// The color index or block type index for rendering matching shapes.
        /// </summary>
        public int VisualThemeIndex;

        public static CellState Empty => new()
        {
            IsOccupied = false,
            ObstacleType = null,
            Integrity = 0,
            VisualThemeIndex = 0
        };

        public bool Equals(CellState other)
        {
            return IsOccupied == other.IsOccupied &&
                   ObstacleType == other.ObstacleType &&
                   Integrity == other.Integrity &&
                   VisualThemeIndex == other.VisualThemeIndex;
        }

        public override bool Equals(object? obj) => obj is CellState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(IsOccupied, ObstacleType, Integrity, VisualThemeIndex);
    }
}
