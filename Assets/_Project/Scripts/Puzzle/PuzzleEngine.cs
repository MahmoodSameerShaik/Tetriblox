using System.Collections.Generic;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Puzzle.Boosters;
using Tetriblox.Puzzle.Bosses;
using Tetriblox.Puzzle.Collectibles;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Environment;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Objectives;
using Tetriblox.Puzzle.Obstacles;
using Tetriblox.Puzzle.Triggers;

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
    /// Fires when a trigger requests a presentation-layer animation by name (e.g. "BossRoar",
    /// "GateOpen"). No subscriber yet - the Presentation phase will consume this.
    /// </summary>
    public class PlayAnimationRequestedEvent : IEvent
    {
        public string AnimationName { get; }
        public PlayAnimationRequestedEvent(string animationName) => AnimationName = animationName;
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
        public TriggerSystem Triggers { get; }
        public EnvironmentManager Environment { get; }
        public CollectibleManager Collectibles { get; }
        public BossManager Bosses { get; }

        public LevelDefinition? CurrentLevel { get; private set; }
        public bool IsLevelActive { get; private set; } = false;

        public PuzzleEngine(GameEngine gameEngine, IEventBus eventBus, ITetribloxLogger logger, RewardService rewardService)
        {
            _gameEngine = gameEngine;
            _eventBus = eventBus;
            _logger = logger;

            // Instantiate Managers
            Objectives = new ObjectiveManager(gameEngine.Board, eventBus, logger);
            Obstacles = new ObstacleManager(gameEngine.Board, eventBus, logger);
            Victory = new VictoryManager(eventBus, logger);
            Failure = new FailureManager(eventBus, logger);
            Triggers = new TriggerSystem(gameEngine.Board, eventBus, logger);
            Environment = new EnvironmentManager(gameEngine.Board, gameEngine, eventBus, logger);
            Collectibles = new CollectibleManager(eventBus, logger, rewardService);
            Bosses = new BossManager(gameEngine.Board, eventBus, logger);

            // Wire trigger action delegates to real board mutations
            Triggers.OnSpawnEntityRequired = (type, pos, data) => SpawnEntityAt(pos, type, data);
            Triggers.OnRemoveEntityRequired = (type, pos) => _gameEngine.Board.SetCell(pos, CellState.Empty);
            Triggers.OnPlayAnimationRequired = animName => _eventBus.Publish(new PlayAnimationRequestedEvent(animName));
            Bosses.OnSpawnEntityRequired = (type, pos, data) => SpawnEntityAt(pos, type, data);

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
            Triggers.Dispose();
            Environment.Dispose();
            Collectibles.Dispose();
            Bosses.Dispose();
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

            // Load triggers and environmental modifiers
            Triggers.LoadTriggers(level.Triggers, level.Boss?.MaxHp ?? 0);
            Environment.LoadModifiers(level.EnvironmentModifiers);

            // Spawn the boss (if any) - after PopulateInitialBoard so it isn't overwritten,
            // and after Triggers.LoadTriggers so UpdateBossHp's initial state is meaningful.
            Bosses.LoadBoss(level.Boss);
        }

        /// <summary>
        /// Spawns a board entity at runtime (e.g. from a trigger's SpawnObstacle action), building
        /// a CellState from the registered entity type and the level-authored block metadata.
        /// </summary>
        private void SpawnEntityAt(Vector2I pos, string type, InitialBlockData data)
        {
            if (!_gameEngine.Board.IsWithinBounds(pos)) return;
            if (ObstacleRegistry.Get(type) == null) return; // Unknown entity type

            CellState cell = new()
            {
                IsOccupied = true,
                ObstacleType = type,
                Integrity = data.Integrity,
                VisualThemeIndex = 99,
                Direction = string.IsNullOrEmpty(data.Direction) ? null : data.Direction,
                Speed = data.Speed,
                Interval = data.Interval,
                Group = string.IsNullOrEmpty(data.Group) ? null : data.Group,
                Mode = string.IsNullOrEmpty(data.Mode) ? null : data.Mode
            };
            _gameEngine.Board.SetCell(pos, cell);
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
                        VisualThemeIndex = 99, // Special coloring index for layout stubs
                        Direction = string.IsNullOrEmpty(block.Direction) ? null : block.Direction,
                        Speed = block.Speed,
                        Interval = block.Interval,
                        Group = string.IsNullOrEmpty(block.Group) ? null : block.Group,
                        Mode = string.IsNullOrEmpty(block.Mode) ? null : block.Mode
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

        public void DestroyBlockAt(Vector2I pos)
        {
            var board = _gameEngine.Board;
            CellState cell = board.GetCell(pos);
            if (!cell.IsOccupied) return;

            _gameEngine.SaveHistoryState();

            string? obstacleType = cell.ObstacleType;
            if (!string.IsNullOrEmpty(obstacleType))
            {
                BoardEntity? obs = ObstacleRegistry.Get(obstacleType);
                if (obs != null)
                {
                    obs.OnCleared(board, pos, ref cell);
                    _eventBus.Publish(new DestroyObstacleObjectiveEvent(obstacleType));
                }
            }

            board.SetCell(pos, CellState.Empty);
            _eventBus.Publish(new Boosters.BlockDestroyedEvent(pos, obstacleType));

            List<int> fullRows = board.GetFullRows();
            if (fullRows.Count > 0)
            {
                _eventBus.Publish(new PreLineClearedEvent(fullRows));
                board.ClearLines(fullRows);
                _eventBus.Publish(new LineClearedEvent(fullRows));
            }
        }

        public void Destroy3x3AreaAt(Vector2I center)
        {
            var board = _gameEngine.Board;
            _gameEngine.SaveHistoryState();

            List<Vector2I> cellsToDestroy = new List<Vector2I>();
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    Vector2I pos = new Vector2I(center.X + dx, center.Y + dy);
                    if (board.IsWithinBounds(pos))
                    {
                        CellState cell = board.GetCell(pos);
                        if (cell.IsOccupied)
                        {
                            cellsToDestroy.Add(pos);
                        }
                    }
                }
            }

            foreach (var pos in cellsToDestroy)
            {
                CellState cell = board.GetCell(pos);
                string? obstacleType = cell.ObstacleType;
                if (!string.IsNullOrEmpty(obstacleType))
                {
                    BoardEntity? obs = ObstacleRegistry.Get(obstacleType);
                    if (obs != null)
                    {
                        obs.OnCleared(board, pos, ref cell);
                        _eventBus.Publish(new DestroyObstacleObjectiveEvent(obstacleType));
                    }
                }
                board.SetCell(pos, CellState.Empty);
                _eventBus.Publish(new Boosters.BlockDestroyedEvent(pos, obstacleType));
            }

            List<int> fullRows = board.GetFullRows();
            if (fullRows.Count > 0)
            {
                _eventBus.Publish(new PreLineClearedEvent(fullRows));
                board.ClearLines(fullRows);
                _eventBus.Publish(new LineClearedEvent(fullRows));
            }

            _eventBus.Publish(new Boosters.BombExplodedEvent(center, cellsToDestroy.Count));
        }
    }
}
