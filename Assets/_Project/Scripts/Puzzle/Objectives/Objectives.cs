using System;

namespace Tetriblox.Puzzle.Objectives
{
    /// <summary>
    /// Base class representing a progress requirement to win a puzzle level.
    /// </summary>
    public abstract class Objective
    {
        public abstract string ObjectiveType { get; }
        public int TargetValue { get; protected set; }
        public int CurrentValue { get; protected set; }
        public string TargetItem { get; protected set; } = string.Empty;

        /// <summary>
        /// Fires when progress towards this objective increments.
        /// </summary>
        public event Action<Objective>? OnProgressChanged;

        public bool IsCompleted => CurrentValue >= TargetValue;

        /// <summary>
        /// Sets up targets and resets current progress counters.
        /// </summary>
        public virtual void Initialize(int targetValue, string targetItem)
        {
            TargetValue = targetValue;
            TargetItem = targetItem;
            CurrentValue = 0;
            OnProgressChanged?.Invoke(this);
        }

        protected void IncrementProgress(int amount = 1)
        {
            if (IsCompleted) return;
            CurrentValue = Math.Min(CurrentValue + amount, TargetValue);
            OnProgressChanged?.Invoke(this);
        }
    }

    /// <summary>Objective: Clear a specific quantity of grid lines.</summary>
    public class ClearLinesObjective : Objective
    {
        public override string ObjectiveType => "ClearLines";

        public void HandleLinesCleared(int linesCount)
        {
            IncrementProgress(linesCount);
        }
    }

    /// <summary>Objective: Clear a specific quantity of obstacles (e.g. "IceBlock").</summary>
    public class DestroyObstacleObjective : Objective
    {
        public override string ObjectiveType => "DestroyObstacle";

        public void HandleObstacleDestroyed(string obstacleType)
        {
            if (obstacleType == TargetItem)
            {
                IncrementProgress();
            }
        }
    }

    /// <summary>Objective: Collect Star blocks from the grid.</summary>
    public class CollectStarsObjective : Objective
    {
        public override string ObjectiveType => "CollectStars";

        public void HandleStarCollected()
        {
            IncrementProgress();
        }
    }

    /// <summary>Objective: Clear all blocks from the playable area.</summary>
    public class ClearBoardObjective : Objective
    {
        public override string ObjectiveType => "ClearBoard";

        public void EvaluateBoardClear(bool isGridEmpty)
        {
            if (isGridEmpty)
            {
                CurrentValue = TargetValue;
                IncrementProgress(0); // Trigger notification
            }
        }
    }
}
