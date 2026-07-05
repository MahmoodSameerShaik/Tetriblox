using Tetriblox.Gameplay;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Objectives;
using Tetriblox.Puzzle.Obstacles;

namespace Tetriblox.Puzzle
{
    /// <summary>
    /// Handles victory condition validation when objectives are complete.
    /// </summary>
    public class VictoryManager
    {
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;

        public VictoryManager(IEventBus eventBus, ITetribloxLogger logger)
        {
            _eventBus = eventBus;
            _logger = logger;
        }

        /// <summary>
        /// Declares victory for the current puzzle level.
        /// </summary>
        public void HandleVictory(int finalScore)
        {
            _logger.Log(LogSeverity.Info, $"[VICTORY] Level completed successfully! Score: {finalScore}", "VICTORY");
            _eventBus.Publish(new VictoryEvent(finalScore));
        }
    }

    /// <summary>
    /// Handles loss condition checking and reports failure states.
    /// </summary>
    public class FailureManager
    {
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;

        public FailureManager(IEventBus eventBus, ITetribloxLogger logger)
        {
            _eventBus = eventBus;
            _logger = logger;
        }

        /// <summary>
        /// Handles level loss when grid overflows or limit conditions fail.
        /// </summary>
        public void HandleFailure(string reason)
        {
            _logger.Log(LogSeverity.Info, $"[FAILURE] Level failed: {reason}", "FAILURE");
            _eventBus.Publish(new FailureEvent(reason));
        }
    }

    /// <summary>
    /// Orchestrator for the Puzzle layer. Integrates grid simulation with level objectives,
    /// obstacle managers, and victory/failure handlers.
    /// </summary>
    public class PuzzleEngine
    {
        private readonly ITetribloxLogger _logger;
        private readonly IEventBus _eventBus;
        private readonly GameEngine _gameEngine;

        public ObjectiveManager Objectives { get; }
        public ObstacleManager Obstacles { get; }
        public VictoryManager Victory { get; }
        public FailureManager Failure { get; }

        public LevelDefinition? CurrentLevel { get; private set; }
        public bool IsLevelActive { get; private set; } = false;

        public PuzzleEngine(GameEngine gameEngine, IEventBus eventBus, ITetribloxLogger logger)
        {
            _gameEngine = gameEngine;
            _eventBus = eventBus;
            _logger = logger;

            // Instantiate Managers
            Objectives = new ObjectiveManager(gameEngine.Board, eventBus, logger);
            Obstacles = new ObstacleManager(gameEngine.Board, eventBus, logger);
            Victory = new VictoryManager(eventBus, logger);
            Failure = new FailureManager(eventBus, logger);

            // Bind success criteria
            Objectives.OnObjectivesFulfilling += OnObjectivesCleared;

            // Subscribe to failure streams from engine
            _eventBus.Subscribe<FailureEvent>(OnEngineFailure);
        }

        /// <summary>
        /// Unsubscribes event bindings.
        /// </summary>
        public void Dispose()
        {
            Objectives.OnObjectivesFulfilling -= OnObjectivesCleared;
            Objectives.Dispose();
            Obstacles.Dispose();
            _eventBus.Unsubscribe<FailureEvent>(OnEngineFailure);
        }

        /// <summary>
        /// Prepares the grid and configures the active level definition.
        /// </summary>
        public void StartLevel(LevelDefinition level, IPieceProvider provider, int seed)
        {
            _logger.Log(LogSeverity.Info, $"Starting Level ID: {level.Id}", "PUZZLE_ENGINE");
            CurrentLevel = level;
            IsLevelActive = true;

            // Reset and configure board
            _gameEngine.StartGame(level.BoardConfig, provider, seed);

            // Pop prepopulated board blockers
            PopulateInitialBoard(level);

            // Load Level objectives
            Objectives.LoadObjectives(level.Objectives);
        }

        private void PopulateInitialBoard(LevelDefinition level)
        {
            if (level.InitialBoard == null) return;

            foreach (var block in level.InitialBoard)
            {
                Vector2I pos = new Vector2I(block.X, block.Y);
                if (_gameEngine.Board.IsWithinBounds(pos))
                {
                    CellState obstacleCell = new()
                    {
                        IsOccupied = true,
                        ObstacleType = string.IsNullOrEmpty(block.Type) ? null : block.Type,
                        Integrity = block.Integrity,
                        VisualThemeIndex = 99 // Special coloring index for layout stubs
                    };
                    _gameEngine.Board.SetCell(pos, obstacleCell);
                }
            }
        }

        private void OnObjectivesCleared()
        {
            if (!IsLevelActive) return;
            IsLevelActive = false;
            
            // Declare victory (Score fallback calculation placeholder)
            Victory.HandleVictory(1000);
        }

        private void OnEngineFailure(FailureEvent evt)
        {
            if (!IsLevelActive) return;
            IsLevelActive = false;

            Failure.HandleFailure(evt.Reason);
        }
    }
}
