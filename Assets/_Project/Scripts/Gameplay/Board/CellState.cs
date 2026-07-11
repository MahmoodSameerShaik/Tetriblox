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

        /// <summary>
        /// Movement/facing direction for directional entities (conveyors, lasers), e.g. "Left"/"Right"/"Up"/"Down".
        /// </summary>
        public string? Direction;

        /// <summary>
        /// Movement speed or laser range in cells, for conveyors/lasers.
        /// </summary>
        public int Speed;

        /// <summary>
        /// Turn interval between activations, for timed/pulsed entities (lasers, conveyors).
        /// </summary>
        public int Interval;

        /// <summary>
        /// Linking identifier for paired entities (portal exits, linked gates/switches).
        /// </summary>
        public string? Group;

        /// <summary>
        /// Execution mode for multi-behavior entities, e.g. laser "Continuous"/"Pulse"/"Triggered"/"Rotating".
        /// </summary>
        public string? Mode;

        public static CellState Empty => new()
        {
            IsOccupied = false,
            ObstacleType = null,
            Integrity = 0,
            VisualThemeIndex = 0,
            Direction = null,
            Speed = 0,
            Interval = 0,
            Group = null,
            Mode = null
        };

        public bool Equals(CellState other)
        {
            return IsOccupied == other.IsOccupied &&
                   ObstacleType == other.ObstacleType &&
                   Integrity == other.Integrity &&
                   VisualThemeIndex == other.VisualThemeIndex &&
                   Direction == other.Direction &&
                   Speed == other.Speed &&
                   Interval == other.Interval &&
                   Group == other.Group &&
                   Mode == other.Mode;
        }

        public override bool Equals(object? obj) => obj is CellState other && Equals(other);

        public override int GetHashCode()
        {
            HashCode hc = new();
            hc.Add(IsOccupied);
            hc.Add(ObstacleType);
            hc.Add(Integrity);
            hc.Add(VisualThemeIndex);
            hc.Add(Direction);
            hc.Add(Speed);
            hc.Add(Interval);
            hc.Add(Group);
            hc.Add(Mode);
            return hc.ToHashCode();
        }
    }
}
