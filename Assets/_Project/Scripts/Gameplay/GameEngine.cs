using System;
using System.Collections.Generic;
using Tetriblox.Gameplay.Board;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Gameplay.Random;
using Tetriblox.Gameplay.Commands;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Gameplay
{
    /// <summary>
    /// Core simulator for Tetriblox gameplay. Orchestrates pieces, board state,
    /// gravity, collision checking, and input execution. Independent of Unity MonoBehaviour.
    /// </summary>
    public class GameEngine
    {
        private readonly ITetribloxLogger _logger;
        private readonly IEventBus _eventBus;
        
        // Configuration parameters (can be configured externally)
        private float _gravityInterval = 1.0f; // Seconds per drop step
        private float _lockDelayDuration = 0.5f; // Seconds of lock delay
        private int _maxLockDelayResets = 15; // Max slides/rotations before forcing lock

        // State trackers
        private float _fallTimer = 0f;
        private float _lockDelayTimer = 0f;
        private int _lockResetCount = 0;
        private bool _isLockDelayActive = false;
        private bool _isGameOver = false;
        private long _tickCounter = 0;

        /// <summary>
        /// Gets the active game board grid.
        /// </summary>
        public Board.Board Board { get; private set; }

        /// <summary>
        /// Gets the active falling piece (null if game hasn't started or is over).
        /// </summary>
        public ActivePiece? ActivePiece { get; private set; }

        /// <summary>
        /// Gets the active piece provider.
        /// </summary>
        public IPieceProvider? PieceProvider { get; private set; }

        /// <summary>
        /// Gets the hold manager.
        /// </summary>
        public HoldManager HoldManager { get; }

        /// <summary>
        /// Gets the random number generator.
        /// </summary>
        public IRandomProvider RandomProvider { get; }

        /// <summary>
        /// Fires when the game tick increments.
        /// </summary>
        public event Action<long>? OnTickIncremented;

        /// <summary>
        /// Initializes a new instance of the <see cref="GameEngine"/> class.
        /// </summary>
        public GameEngine(
            IRandomProvider randomProvider,
            IEventBus eventBus,
            ITetribloxLogger logger)
        {
            RandomProvider = randomProvider;
            _eventBus = eventBus;
            _logger = logger;
            
            // Establish sub-systems (default configurations will be overwritten on StartGame)
            Board = new Board.Board(BoardConfiguration.Default, logger);
            HoldManager = new HoldManager(logger);
        }

        /// <summary>
        /// Configures engine parameters (lock delay, gravity, etc.) dynamically.
        /// </summary>
        public void Configure(float gravityInterval, float lockDelay, int maxResets)
        {
            _gravityInterval = gravityInterval;
            _lockDelayDuration = lockDelay;
            _maxLockDelayResets = maxResets;
        }

        /// <summary>
        /// Resets board, queue, and hold, then spawns the first piece using seed coordinates.
        /// </summary>
        public void StartGame(BoardConfiguration boardConfig, IPieceProvider provider, int seed)
        {
            _logger.Log(LogSeverity.Info, $"Starting Game Engine with Seed: {seed}", "ENGINE");
            RandomProvider.SetSeed(seed);
            
            Board = new Board.Board(boardConfig, _logger);
            PieceProvider = provider;
            PieceProvider.Reset();
            HoldManager.Reset();

            _isGameOver = false;
            _tickCounter = 0;
            _fallTimer = 0f;
            _lockDelayTimer = 0f;
            _lockResetCount = 0;
            _isLockDelayActive = false;

            SpawnNextPiece();
        }

        /// <summary>
        /// Advances the game physics simulation time. Drops piece, ticks lock delay, registers grid ticks.
        /// </summary>
        public void Update(float deltaTime)
        {
            if (_isGameOver || ActivePiece == null)
            {
                return;
            }

            _tickCounter++;
            OnTickIncremented?.Invoke(_tickCounter);

            // 1. Evaluate lock delay if resting on top of another block or floor
            if (IsResting())
            {
                if (!_isLockDelayActive)
                {
                    _isLockDelayActive = true;
                    _lockDelayTimer = 0f;
                }

                _lockDelayTimer += deltaTime;
                if (_lockDelayTimer >= _lockDelayDuration)
                {
                    LockPiece();
                    return;
                }
            }
            else
            {
                _isLockDelayActive = false;
                _lockDelayTimer = 0f;
            }

            // 2. Evaluate normal gravity drop
            _fallTimer += deltaTime;
            if (_fallTimer >= _gravityInterval)
            {
                _fallTimer = 0f;
                if (!IsResting())
                {
                    ActivePiece.Move(Vector2I.Down);
                    _eventBus.Publish(new PieceMovedEvent(ActivePiece.Position));
                }
            }
        }

        /// <summary>
        /// Evaluates and runs a player input action.
        /// </summary>
        /// <param name="command">The concrete command to execute.</param>
        /// <returns>True if the command succeeded and state changed, false otherwise.</returns>
        public bool ExecuteCommand(IGameplayCommand command)
        {
            if (_isGameOver || ActivePiece == null)
            {
                return false;
            }

            bool commandSucceeded = false;

            if (command is MoveLeftCommand)
            {
                commandSucceeded = TryMove(Vector2I.Left);
            }
            else if (command is MoveRightCommand)
            {
                commandSucceeded = TryMove(Vector2I.Right);
            }
            else if (command is RotateCommand rotateCmd)
            {
                commandSucceeded = TryRotate(rotateCmd.Direction);
            }
            else if (command is SoftDropCommand)
            {
                commandSucceeded = TryMove(Vector2I.Down);
                if (commandSucceeded)
                {
                    _fallTimer = 0f; // Reset normal gravity fall step
                }
            }
            else if (command is HardDropCommand)
            {
                ExecuteHardDrop();
                commandSucceeded = true;
            }
            else if (command is HoldCommand)
            {
                commandSucceeded = ExecuteHold();
            }

            return commandSucceeded;
        }

        private bool TryMove(Vector2I direction)
        {
            if (ActivePiece == null) return false;

            Vector2I[] relativeBlocks = TetrominoData.GetBlocks(ActivePiece.Type, ActivePiece.Rotation);
            Vector2I targetPos = ActivePiece.Position + direction;

            if (!Board.CheckCollision(relativeBlocks, targetPos))
            {
                ActivePiece.Move(direction);
                
                // If movement occurred during lock delay, reset timer
                if (_isLockDelayActive && _lockResetCount < _maxLockDelayResets)
                {
                    _lockDelayTimer = 0f;
                    _lockResetCount++;
                }

                _eventBus.Publish(new PieceMovedEvent(ActivePiece.Position));
                return true;
            }
            return false;
        }

        private bool TryRotate(int direction)
        {
            if (ActivePiece == null) return false;

            RotationState currentRot = ActivePiece.Rotation;
            RotationState targetRot = ActivePiece.GetNextRotationState(direction);

            Vector2I[] relativeBlocks = TetrominoData.GetBlocks(ActivePiece.Type, targetRot);
            Vector2I[] kicks = SRSData.GetKicks(ActivePiece.Type, currentRot, targetRot);

            // Test SRS kicks one by one
            foreach (Vector2I kickOffset in kicks)
            {
                Vector2I testPos = ActivePiece.Position + kickOffset;
                if (!Board.CheckCollision(relativeBlocks, testPos))
                {
                    ActivePiece.Position = testPos;
                    ActivePiece.SetRotation(targetRot);

                    // Reset lock delay on rotation
                    if (_isLockDelayActive && _lockResetCount < _maxLockDelayResets)
                    {
                        _lockDelayTimer = 0f;
                        _lockResetCount++;
                    }

                    _eventBus.Publish(new PieceRotatedEvent(ActivePiece.Rotation));
                    return true;
                }
            }
            return false;
        }

        private void ExecuteHardDrop()
        {
            if (ActivePiece == null) return;

            Vector2I ghostPos = CalculateGhostPosition();
            Vector2I dropOffset = ghostPos - ActivePiece.Position;
            ActivePiece.Move(dropOffset);
            
            _eventBus.Publish(new PieceMovedEvent(ActivePiece.Position));
            LockPiece();
        }

        private bool ExecuteHold()
        {
            if (ActivePiece == null || PieceProvider == null) return false;

            TetrominoType currentType = ActivePiece.Type;
            if (HoldManager.TrySwap(currentType, out TetrominoType? previousHeld))
            {
                if (previousHeld.HasValue)
                {
                    SpawnPiece(previousHeld.Value);
                }
                else
                {
                    SpawnNextPiece();
                }
                
                _eventBus.Publish(new PowerupUsedEvent("Hold"));
                return true;
            }
            return false;
        }

        private bool IsResting()
        {
            if (ActivePiece == null) return false;
            
            Vector2I[] relativeBlocks = TetrominoData.GetBlocks(ActivePiece.Type, ActivePiece.Rotation);
            Vector2I checkPos = ActivePiece.Position + Vector2I.Down;
            
            return Board.CheckCollision(relativeBlocks, checkPos);
        }

        /// <summary>
        /// Projects the active piece downward to calculate snap-to-floor landing coordinates.
        /// </summary>
        public Vector2I CalculateGhostPosition()
        {
            if (ActivePiece == null) return Vector2I.Zero;

            Vector2I[] relativeBlocks = TetrominoData.GetBlocks(ActivePiece.Type, ActivePiece.Rotation);
            Vector2I checkPos = ActivePiece.Position;

            while (!Board.CheckCollision(relativeBlocks, checkPos + Vector2I.Down))
            {
                checkPos += Vector2I.Down;
            }

            return checkPos;
        }

        private void SpawnNextPiece()
        {
            if (PieceProvider == null) return;
            TetrominoType nextType = PieceProvider.NextPiece();
            SpawnPiece(nextType);
        }

        private void SpawnPiece(TetrominoType type)
        {
            Vector2I spawnPos = Board.Configuration.SpawnPosition;
            ActivePiece = new ActivePiece(type, spawnPos);
            
            _fallTimer = 0f;
            _lockDelayTimer = 0f;
            _lockResetCount = 0;
            _isLockDelayActive = false;

            // Immediately check for spawn collision (Block out failure condition)
            Vector2I[] blocks = ActivePiece.GetBoardBlocks();
            if (Board.CheckCollision(TetrominoData.GetBlocks(type, RotationState.Spawn), spawnPos))
            {
                _isGameOver = true;
                _eventBus.Publish(new FailureEvent("Block Out: Grid space is filled."));
                _logger.Log(LogSeverity.Info, "Game Over: Spawn blocked.", "ENGINE");
                return;
            }

            _eventBus.Publish(new PieceSpawnedEvent(type));
        }

        private void LockPiece()
        {
            if (ActivePiece == null) return;

            Vector2I[] absoluteBlocks = ActivePiece.GetBoardBlocks();
            int visualThemeIndex = (int)ActivePiece.Type + 1; // 1-indexed theme coloring

            _logger.Log(LogSeverity.Verbose, $"Locking piece: {ActivePiece.Type} at {ActivePiece.Position}", "ENGINE");

            // 1. Lock blocks into board
            foreach (var block in absoluteBlocks)
            {
                CellState lockedCell = new()
                {
                    IsOccupied = true,
                    VisualThemeIndex = visualThemeIndex,
                    ObstacleType = null
                };
                Board.SetCell(block, lockedCell);
            }

            _eventBus.Publish(new PieceLockedEvent(ActivePiece.Type, ActivePiece.Position));

            // 2. Perform line clears
            List<int> fullRows = Board.GetFullRows();
            if (fullRows.Count > 0)
            {
                _eventBus.Publish(new PreLineClearedEvent(fullRows));
                Board.ClearLines(fullRows);
                _eventBus.Publish(new LineClearedEvent(fullRows));
            }

            // 3. Reset hold swap lock
            HoldManager.ReleaseLock();

            // 4. Check block lock-out (lock completely above visible boundaries)
            bool allLockedAboveVisible = true;
            foreach (var block in absoluteBlocks)
            {
                if (block.Y < Board.Configuration.Height)
                {
                    allLockedAboveVisible = false;
                    break;
                }
            }

            if (allLockedAboveVisible)
            {
                _isGameOver = true;
                _eventBus.Publish(new FailureEvent("Lock Out: Locked blocks overflow visible height."));
                _logger.Log(LogSeverity.Info, "Game Over: Locked block overflow.", "ENGINE");
                return;
            }

            // 5. Spawn next
            SpawnNextPiece();
        }
    }
}
