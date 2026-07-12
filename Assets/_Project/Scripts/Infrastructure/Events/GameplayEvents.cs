using System.Collections.Generic;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Pieces;

namespace Tetriblox.Infrastructure.Events
{
    /// <summary>Fires when a new tetromino spawns on the board.</summary>
    public class PieceSpawnedEvent : IEvent
    {
        public TetrominoType PieceType { get; }
        public PieceSpawnedEvent(TetrominoType type) => PieceType = type;
    }

    /// <summary>Fires when the active piece moves left, right, or slides down.</summary>
    public class PieceMovedEvent : IEvent
    {
        public Vector2I NewPosition { get; }
        public PieceMovedEvent(Vector2I pos) => NewPosition = pos;
    }

    /// <summary>Fires when the active piece rotates. Represents the target orientation.</summary>
    public class PieceRotatedEvent : IEvent
    {
        public RotationState NewRotation { get; }
        public PieceRotatedEvent(RotationState rotation) => NewRotation = rotation;
    }

    /// <summary>Fires when the active piece is locked into the board cells.</summary>
    public class PieceLockedEvent : IEvent
    {
        public TetrominoType PieceType { get; }
        public Vector2I LockPosition { get; }
        public Vector2I[] AbsoluteBlocks { get; }

        public PieceLockedEvent(TetrominoType type, Vector2I pos, Vector2I[] absoluteBlocks)
        {
            PieceType = type;
            LockPosition = pos;
            AbsoluteBlocks = absoluteBlocks;
        }
    }

    /// <summary>Fires when one or more grid lines are successfully cleared.</summary>
    public class LineClearedEvent : IEvent
    {
        public List<int> RowIndices { get; }

        /// <summary>Consecutive line-clearing locks in a row (1 = first clear, 2 = back-to-back, ...).</summary>
        public int ComboCount { get; }

        public LineClearedEvent(List<int> rows, int comboCount = 0)
        {
            RowIndices = rows;
            ComboCount = comboCount;
        }
    }

    /// <summary>Fires BEFORE lines are cleared and grid rows are shifted downward.</summary>
    public class PreLineClearedEvent : IEvent
    {
        public List<int> RowIndices { get; }
        public PreLineClearedEvent(List<int> rows) => RowIndices = rows;
    }

    /// <summary>Fires when level victory objectives are fulfilled.</summary>
    public class VictoryEvent : IEvent
    {
        public int Score { get; }
        public VictoryEvent(int score) => Score = score;
    }

    /// <summary>Fires when blocks overflow the board visible height bounds.</summary>
    public class FailureEvent : IEvent
    {
        public string Reason { get; }
        public FailureEvent(string reason) => Reason = reason;
    }

    /// <summary>Fires when a powerup is activated.</summary>
    public class PowerupUsedEvent : IEvent
    {
        public string PowerupType { get; }
        public PowerupUsedEvent(string type) => PowerupType = type;
    }

    /// <summary>Fires when the gameplay score changes.</summary>
    public class ScoreChangedEvent : IEvent
    {
        public int Score { get; }
        public ScoreChangedEvent(int score) => Score = score;
    }

    /// <summary>Fires when a gameplay history snapshot is recorded.</summary>
    public class SaveHistoryEvent : IEvent
    {
    }

    /// <summary>Fires when a turn (piece lock + line clear resolution) finishes, for turn-based
    /// board entity and trigger evaluation (conveyors, lasers, switches, triggers).</summary>
    public class TurnFinishedEvent : IEvent
    {
    }
}
