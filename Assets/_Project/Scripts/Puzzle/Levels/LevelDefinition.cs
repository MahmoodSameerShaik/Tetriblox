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

        // Sprint 9 Advanced board entity configurations
        public string Direction = string.Empty;  // For conveyors, lasers, etc. ("Left", "Right", "Up", "Down")
        public int Speed = 1;                    // Speed attribute (conveyors)
        public int Interval = 1;                 // Trigger interval or turn delay (conveyors, lasers)
        public string Group = string.Empty;      // Association grouping (portal exits, linked gates)
        public string Mode = string.Empty;       // Execution mode (lasers: "Continuous", "Pulse", "Triggered", "Rotating")
    }

    /// <summary>
    /// Data structure defining an objective requirement for level completion.
    /// </summary>
    [Serializable]
    public class ObjectiveConfig
    {
        /// <summary>
        /// Type of objective: "ClearLines", "DestroyObstacle", "CollectStars", "ClearBoard", "SurviveTurns", "ReachScore", "ActivateSwitches".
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
    /// Serializable boss details configured per level.
    /// </summary>
    [Serializable]
    public class BossConfig
    {
        public string BossType = string.Empty;     // "ForestGuardian", "IceTitan", "Volcano", "Machine"
        public int MaxHp = 10;
        public int ActionInterval = 3;
    }

    /// <summary>
    /// Serializable triggers connecting puzzle conditions to board actions.
    /// </summary>
    [Serializable]
    public class LevelTriggerConfig
    {
        public string ConditionType = string.Empty; // "TurnCount", "BlockDestroyed", "SwitchActivated", "ObjectiveCompleted", "CollectiblePicked", "BossHpChanged", "PieceLocked"
        public int ConditionVal;
        public string ConditionItem = string.Empty;
        public int SwitchX;
        public int SwitchY;

        public string ActionType = string.Empty;    // "SpawnObstacle", "RemoveObstacle", "OpenGate", "ActivateLaser", "SpawnCollectible", "ChangeEnvironment", "PlayAnimation", "WinGame", "LoseGame"
        public int ActionX;
        public int ActionY;
        public string ActionItem = string.Empty;
        public int ActionVal;
    }

    /// <summary>
    /// Configuration descriptor representing all details needed to compile a puzzle level.
    /// Uses version tracking to ensure migration safety.
    /// </summary>
    [Serializable]
    public class LevelDefinition
    {
        public string Id = string.Empty;
        public string WorldId = "world_1";
        public string DifficultyTier = "Normal";
        public int TimeLimit = 0;
        public bool AllowBoostersInLevel = true;
        public int Version = 1;
        public LevelMetadata Metadata = new();
        public BoardConfiguration BoardConfig = BoardConfiguration.Default;
        
        /// <summary>
        /// List of pieces to deliver in sequence. If empty, defaults to 7-bag randomizer.
        /// </summary>
        public List<string> PieceSequence = new();

        /// <summary>
        /// Maximum number of piece placements allowed before failure (0 = infinite).
        /// </summary>
        public int PlacementLimit = 0;

        /// <summary>
        /// Subset of piece types allowed in the randomizer bag (e.g., ["T", "L", "J"]). If empty, all are allowed.
        /// </summary>
        public List<string> AllowedPieceTypes = new();
        
        /// <summary>
        /// Setup blocks prepopulated on the grid.
        /// </summary>
        public List<InitialBlockData> InitialBoard = new();

        /// <summary>
        /// Requirements needed to solve this puzzle.
        /// </summary>
        public List<ObjectiveConfig> Objectives = new();

        /// <summary>
        /// Boss settings for the level.
        /// </summary>
        public BossConfig Boss = new();

        /// <summary>
        /// Modifiers defining passive environment hazards.
        /// </summary>
        public List<string> EnvironmentModifiers = new();

        /// <summary>
        /// Actions triggered by gameplay events.
        /// </summary>
        public List<LevelTriggerConfig> Triggers = new();

        /// <summary>
        /// World map X position in content panel space. -1 = auto-computed by level index using sine curve.
        /// Set manually to create branches, secret paths, or boss islands.
        /// </summary>
        public float MapX = -1f;

        /// <summary>
        /// World map Y position in content panel space. -1 = auto-computed by level index.
        /// </summary>
        public float MapY = -1f;

        /// <summary>
        /// Visual node type on the world map: "normal" | "boss" | "secret" | "branch"
        /// </summary>
        public string NodeType = "normal";
    }
}
