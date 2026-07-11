using System;
using System.Collections.Generic;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Gameplay.Board;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Obstacles;
using Tetriblox.Puzzle.Triggers;

namespace Tetriblox.Puzzle.Objectives
{
    /// <summary>
    /// Tracks active level goals, handles progression events, and signals victory parameters.
    /// </summary>
    public class ObjectiveManager
    {
        private readonly Gameplay.Board.Board _board;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private readonly List<Objective> _activeObjectives = new();

        /// <summary>
        /// Gets the current read-only list of active objectives.
        /// </summary>
        public IReadOnlyList<Objective> ActiveObjectives => _activeObjectives;

        /// <summary>
        /// Fires when all active objectives are completed.
        /// </summary>
        public event Action? OnObjectivesFulfilling;

        /// <summary>
        /// Initializes a new instance of the <see cref="ObjectiveManager"/> class.
        /// </summary>
        public ObjectiveManager(Gameplay.Board.Board board, IEventBus eventBus, ITetribloxLogger logger)
        {
            _board = board;
            _eventBus = eventBus;
            _logger = logger;

            // Subscribe to gameplay events that impact goals
            _eventBus.Subscribe<LineClearedEvent>(OnLinesCleared);
            _eventBus.Subscribe<DestroyObstacleObjectiveEvent>(OnObstacleCleared);
            _eventBus.Subscribe<PieceLockedEvent>(OnPieceLocked);
            _eventBus.Subscribe<PreLineClearedEvent>(OnPreLineCleared);
            _eventBus.Subscribe<ScoreChangedEvent>(OnScoreChanged);
            _eventBus.Subscribe<CollectiblePickedEvent>(OnCollectiblePicked);
        }

        /// <summary>
        /// Unsubscribes handlers to prevent memory leaks.
        /// </summary>
        public void Dispose()
        {
            _eventBus.Unsubscribe<LineClearedEvent>(OnLinesCleared);
            _eventBus.Unsubscribe<DestroyObstacleObjectiveEvent>(OnObstacleCleared);
            _eventBus.Unsubscribe<PieceLockedEvent>(OnPieceLocked);
            _eventBus.Unsubscribe<PreLineClearedEvent>(OnPreLineCleared);
            _eventBus.Unsubscribe<ScoreChangedEvent>(OnScoreChanged);
            _eventBus.Unsubscribe<CollectiblePickedEvent>(OnCollectiblePicked);
        }

        /// <summary>
        /// Configures objectives from the level definition config list.
        /// </summary>
        public void LoadObjectives(IEnumerable<ObjectiveConfig> configs)
        {
            _activeObjectives.Clear();
            if (configs == null) return;

            foreach (var cfg in configs)
            {
                Objective? obj = CreateObjectiveInstance(cfg.Type);
                if (obj != null)
                {
                    obj.Initialize(cfg.TargetValue, cfg.TargetItem);
                    obj.OnProgressChanged += EvaluateObjectiveProgress;
                    _activeObjectives.Add(obj);
                    _logger.Log(LogSeverity.Info, $"Loaded Level Objective: {cfg.Type} (target={cfg.TargetValue})", "PUZZLE");
                }
            }
        }

        public List<int> GetObjectivesProgress()
        {
            var progress = new List<int>();
            foreach (var obj in _activeObjectives)
            {
                progress.Add(obj.CurrentValue);
            }
            return progress;
        }

        public void RestoreObjectivesProgress(List<int> progress)
        {
            if (progress == null || progress.Count != _activeObjectives.Count) return;
            for (int i = 0; i < _activeObjectives.Count; i++)
            {
                _activeObjectives[i].RestoreProgress(progress[i]);
            }
        }

        /// <summary>
        /// Checks whether all registered level objectives have been satisfied.
        /// </summary>
        public bool AreAllObjectivesCompleted()
        {
            if (_activeObjectives.Count == 0) return false;

            foreach (var obj in _activeObjectives)
            {
                if (!obj.IsCompleted) return false;
            }
            return true;
        }

        private Objective? CreateObjectiveInstance(string type)
        {
            return type switch
            {
                "ClearLines" => new ClearLinesObjective(),
                "DestroyObstacle" => new DestroyObstacleObjective(),
                "CollectStars" => new CollectStarsObjective(),
                "ClearBoard" => new ClearBoardObjective(),
                "CollectColor" => new CollectColorObjective(),
                "ReachScore" => new ReachScoreObjective(),
                "CollectItems" => new CollectItemsObjective(),
                _ => null
            };
        }

        private void EvaluateObjectiveProgress(Objective obj)
        {
            _eventBus.Publish(new GoalProgressEvent(obj.ObjectiveType, obj.CurrentValue, obj.TargetValue));

            if (AreAllObjectivesCompleted())
            {
                _logger.Log(LogSeverity.Info, "All active puzzle objectives have been solved!", "PUZZLE");
                OnObjectivesFulfilling?.Invoke();
            }
        }

        private void OnLinesCleared(LineClearedEvent evt)
        {
            foreach (var obj in _activeObjectives)
            {
                if (obj is ClearLinesObjective linesObj)
                {
                    linesObj.HandleLinesCleared(evt.RowIndices.Count);
                }
            }
        }

        private void OnObstacleCleared(DestroyObstacleObjectiveEvent evt)
        {
            foreach (var obj in _activeObjectives)
            {
                if (obj is DestroyObstacleObjective destObj)
                {
                    destObj.HandleObstacleDestroyed(evt.ObstacleType);
                }
                else if (obj is CollectStarsObjective starObj && evt.ObstacleType == "StarBlock")
                {
                    starObj.HandleStarCollected();
                }
            }
        }

        private void OnPieceLocked(PieceLockedEvent evt)
        {
            // Evaluate clear board objective status
            bool isGridEmpty = CheckIfBoardIsEmpty();
            foreach (var obj in _activeObjectives)
            {
                if (obj is ClearBoardObjective cbObj)
                {
                    cbObj.EvaluateBoardClear(isGridEmpty);
                }
            }
        }

        private bool CheckIfBoardIsEmpty()
        {
            for (int x = 0; x < _board.Configuration.Width; x++)
            {
                for (int y = 0; y < _board.Configuration.Height; y++)
                {
                    if (_board.GetCell(new Vector2I(x, y)).IsOccupied)
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private void OnPreLineCleared(PreLineClearedEvent evt)
        {
            foreach (int y in evt.RowIndices)
            {
                for (int x = 0; x < _board.Configuration.Width; x++)
                {
                    CellState cell = _board.GetCell(new Vector2I(x, y));
                    if (cell.IsOccupied && string.IsNullOrEmpty(cell.ObstacleType))
                    {
                        int themeIdx = cell.VisualThemeIndex - 1;
                        if (themeIdx >= 0 && themeIdx < 7)
                        {
                            TetrominoType pieceType = (TetrominoType)themeIdx;
                            foreach (var obj in _activeObjectives)
                            {
                                if (obj is CollectColorObjective colorObj)
                                {
                                    colorObj.HandleBlocksCleared(pieceType, 1);
                                }
                            }
                        }
                    }
                }
            }
        }

        private void OnScoreChanged(ScoreChangedEvent evt)
        {
            foreach (var obj in _activeObjectives)
            {
                if (obj is ReachScoreObjective scoreObj)
                {
                    scoreObj.HandleScoreChanged(evt.Score);
                }
            }
        }

        private void OnCollectiblePicked(CollectiblePickedEvent evt)
        {
            foreach (var obj in _activeObjectives)
            {
                if (obj is CollectItemsObjective itemsObj)
                {
                    itemsObj.HandleCollectiblePicked(evt.CollectibleId);
                }
            }
        }
    }

    /// <summary>
    /// Event dispatched when progress occurs on any level objective.
    /// </summary>
    public class GoalProgressEvent : IEvent
    {
        public string GoalType { get; }
        public int Current { get; }
        public int Target { get; }

        public GoalProgressEvent(string type, int current, int target)
        {
            GoalType = type;
            Current = current;
            Target = target;
        }
    }
}
