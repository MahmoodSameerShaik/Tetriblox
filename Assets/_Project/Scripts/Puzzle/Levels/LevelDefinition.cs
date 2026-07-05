using System;
using System.Collections.Generic;
using Tetriblox.Gameplay.Board;
using Tetriblox.Gameplay.Pieces;

namespace Tetriblox.Puzzle.Levels
{
    /// <summary>
    /// Metadata describing the name, difficulty, and score thresholds of a level.
    /// </summary>
    [Serializable]
    public class LevelMetadata
    {
        public string Name = string.Empty;
        public string Difficulty = "Medium";
        public int TargetScore = 1000;
        public int Star1Threshold = 500;
        public int Star2Threshold = 1000;
        public int Star3Threshold = 1500;
    }

    /// <summary>
    /// Data structure representing a grid cell populated at level startup (e.g. blockers or obstacles).
    /// </summary>
    [Serializable]
    public class InitialBlockData
    {
        public int X;
        public int Y;
        
        /// <summary>
        /// Type of obstacle or block (e.g., "IceBlock", "SteelBlock", "LockedBlock").
        /// </summary>
        public string Type = string.Empty;
        public int Integrity = 1;
    }

    /// <summary>
    /// Data structure defining an objective requirement for level completion.
    /// </summary>
    [Serializable]
    public class ObjectiveConfig
    {
        /// <summary>
        /// Type of objective: "ClearLines", "DestroyObstacle", "CollectStars", "ClearBoard".
        /// </summary>
        public string Type = string.Empty;

        /// <summary>
        /// Target numerical value required to complete the objective.
        /// </summary>
        public int TargetValue = 1;
        
        /// <summary>
        /// Optional target item/obstacle string.
        /// </summary>
        public string TargetItem = string.Empty;
    }

    /// <summary>
    /// Configuration descriptor representing all details needed to compile a puzzle level.
    /// Uses version tracking to ensure migration safety.
    /// </summary>
    [Serializable]
    public class LevelDefinition
    {
        public string Id = string.Empty;
        public int Version = 1;
        public LevelMetadata Metadata = new();
        public BoardConfiguration BoardConfig = BoardConfiguration.Default;
        
        /// <summary>
        /// List of pieces to deliver in sequence. If empty, defaults to 7-bag randomizer.
        /// </summary>
        public List<string> PieceSequence = new();
        
        /// <summary>
        /// Setup blocks prepopulated on the grid.
        /// </summary>
        public List<InitialBlockData> InitialBoard = new();

        /// <summary>
        /// Requirements needed to solve this puzzle.
        /// </summary>
        public List<ObjectiveConfig> Objectives = new();
    }
}
