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
        private int _comboCount = 0;
        private readonly Stack<HistoryState> _history = new();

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
        /// Gets whether the game has ended (block-out or lock-out).
        /// </summary>
        public bool IsGameOver => _isGameOver;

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
            
            Board.Resize(boardConfig);
            PieceProvider = provider;
            PieceProvider.Reset();
            HoldManager.Reset();

            _isGameOver = false;
            _history.Clear();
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
        /// Attempts to move the active piece by the given offset, subject to normal collision
        /// rules. Used by non-input movement sources (e.g. board modifiers like Wind) that need
        /// the same collision-checked, event-published move path as player input.
        /// </summary>
        /// <returns>True if the move succeeded.</returns>
        public bool TryMoveActivePiece(Vector2I direction)
        {
            if (_isGameOver || ActivePiece == null) return false;
            return TryMove(direction);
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

            SaveHistoryState(ActivePiece.Type);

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

            SaveHistoryState(ActivePiece.Type);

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

            _eventBus.Publish(new PieceLockedEvent(ActivePiece.Type, ActivePiece.Position, absoluteBlocks));

            // 2. Perform line clears
            List<int> fullRows = Board.GetFullRows();
            if (fullRows.Count > 0)
            {
                _comboCount++;
                _eventBus.Publish(new PreLineClearedEvent(fullRows));
                Board.ClearLines(fullRows);
                _eventBus.Publish(new LineClearedEvent(fullRows, _comboCount));
            }
            else
            {
                _comboCount = 0;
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

            // 6. Notify turn-based systems (board entities, triggers, modifiers) that the turn resolved
            _eventBus.Publish(new TurnFinishedEvent());
        }

        private void SaveHistoryState(TetrominoType activeTypeBeforeSpawn)
        {
            int w = Board.Configuration.Width;
            int h = Board.Configuration.TotalHeight;
            CellState[,] gridCopy = new CellState[w, h];
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    gridCopy[x, y] = Board.GetCell(new Vector2I(x, y));
                }
            }

            // Cap the history stack size to prevent memory leakages
            if (_history.Count >= 20)
            {
                var temp = new List<HistoryState>(_history);
                temp.Reverse();
                temp.RemoveAt(0);
                _history.Clear();
                for (int idx = 0; idx < temp.Count; idx++)
                {
                    _history.Push(temp[idx]);
                }
            }

            List<TetrominoType> queueCopy = new List<TetrominoType>();
            if (PieceProvider is BagRandomPieceProvider bag)
            {
                queueCopy.AddRange(bag.QueueCopy);
            }

            _history.Push(new HistoryState
            {
                GridCopy = gridCopy,
                HeldPiece = HoldManager.HeldPiece,
                CanSwap = HoldManager.CanSwap,
                HasActivePiece = ActivePiece != null,
                ActivePieceType = ActivePiece != null ? ActivePiece.Type : activeTypeBeforeSpawn,
                ActivePiecePosition = ActivePiece != null ? ActivePiece.Position : Vector2I.Zero,
                ActivePieceRotation = ActivePiece != null ? ActivePiece.Rotation : RotationState.Spawn,
                PieceQueue = queueCopy,
                FallTimer = _fallTimer,
                LockDelayTimer = _lockDelayTimer
            });

            // Trigger event-driven history save inside GameController
            _eventBus.Publish(new SaveHistoryEvent());
        }

        public bool Undo()
        {
            if (_history.Count == 0 || _isGameOver) return false;

            HistoryState state = _history.Pop();

            // 1. Restore Board Cells
            int w = Board.Configuration.Width;
            int h = Board.Configuration.TotalHeight;
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    Board.SetCell(new Vector2I(x, y), state.GridCopy[x, y]);
                }
            }

            // 2. Restore Hold Manager
            HoldManager.RestoreState(state.HeldPiece, state.CanSwap);

            // 3. Restore Piece Queue
            if (PieceProvider is BagRandomPieceProvider bag)
            {
                bag.RestoreQueue(state.PieceQueue);
            }

            // 4. Restore Timers
            _fallTimer = state.FallTimer;
            _lockDelayTimer = state.LockDelayTimer;

            // 5. Restore Active Piece
            if (state.HasActivePiece)
            {
                SpawnPiece(state.ActivePieceType);
                if (ActivePiece != null)
                {
                    ActivePiece.Move(state.ActivePiecePosition - ActivePiece.Position);
                    ActivePiece.SetRotation(state.ActivePieceRotation);
                }
            }
            else
            {
                ActivePiece = null;
            }

            _logger.Log(LogSeverity.Info, $"Undo executed. Re-spawned piece {state.ActivePieceType}", "ENGINE");
            return true;
        }

        public bool GetHint(out int bestX, out RotationState bestRot)
        {
            bestX = 0;
            bestRot = RotationState.Spawn;
            if (ActivePiece == null || _isGameOver) return false;

            double bestScore = double.NegativeInfinity;

            foreach (RotationState rot in Enum.GetValues(typeof(RotationState)))
            {
                Vector2I[] blocks = TetrominoData.GetBlocks(ActivePiece.Type, rot);
                int minBlockX = int.MaxValue;
                int maxBlockX = int.MinValue;
                foreach (var b in blocks)
                {
                    if (b.X < minBlockX) minBlockX = b.X;
                    if (b.X > maxBlockX) maxBlockX = b.X;
                }

                for (int x = -minBlockX; x < Board.Configuration.Width - maxBlockX; x++)
                {
                    int dropY = FindDropY(blocks, x);
                    if (dropY < 0) continue;

                    double score = EvaluatePlacement(blocks, x, dropY);
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestX = x;
                        bestRot = rot;
                    }
                }
            }

            return bestScore > double.NegativeInfinity;
        }

        private int FindDropY(Vector2I[] blocks, int colX)
        {
            int currentY = Board.Configuration.TotalHeight - 1;
            while (currentY >= 0)
            {
                if (Board.CheckCollision(blocks, new Vector2I(colX, currentY)))
                {
                    return currentY + 1;
                }
                currentY--;
            }
            return 0;
        }

        private double EvaluatePlacement(Vector2I[] blocks, int colX, int dropY)
        {
            int w = Board.Configuration.Width;
            int h = Board.Configuration.TotalHeight;

            int[] heights = new int[w];
            for (int x = 0; x < w; x++)
            {
                for (int y = h - 1; y >= 0; y--)
                {
                    if (Board.GetCell(new Vector2I(x, y)).IsOccupied || IsSimulatedOccupied(x, y, blocks, colX, dropY))
                    {
                        heights[x] = y + 1;
                        break;
                    }
                }
            }

            int holes = 0;
            for (int x = 0; x < w; x++)
            {
                bool blockAbove = false;
                for (int y = h - 1; y >= 0; y--)
                {
                    bool cellOccupied = Board.GetCell(new Vector2I(x, y)).IsOccupied || IsSimulatedOccupied(x, y, blocks, colX, dropY);
                    if (cellOccupied)
                    {
                        blockAbove = true;
                    }
                    else if (blockAbove && y < Board.Configuration.Height)
                    {
                        holes++;
                    }
                }
            }

            int bumpiness = 0;
            for (int x = 0; x < w - 1; x++)
            {
                bumpiness += Math.Abs(heights[x] - heights[x + 1]);
            }

            int aggregateHeight = 0;
            for (int x = 0; x < w; x++)
            {
                aggregateHeight += heights[x];
            }

            return -0.51 * aggregateHeight - 0.35 * holes - 0.18 * bumpiness;
        }

        private bool IsSimulatedOccupied(int x, int y, Vector2I[] blocks, int colX, int dropY)
        {
            foreach (var b in blocks)
            {
                if (b.X + colX == x && b.Y + dropY == y)
                {
                    return true;
                }
            }
            return false;
        }

        public void SaveHistoryState()
        {
            if (ActivePiece != null)
            {
                SaveHistoryState(ActivePiece.Type);
            }
        }

        public Vector2I CalculateLandingPosition(TetrominoType type, RotationState rotation, int xPos)
        {
            Vector2I[] relativeBlocks = TetrominoData.GetBlocks(type, rotation);
            
            int minX = int.MaxValue;
            int maxX = int.MinValue;
            foreach (var b in relativeBlocks)
            {
                if (b.X < minX) minX = b.X;
                if (b.X > maxX) maxX = b.X;
            }
            
            int limitRight = Board.Configuration.Width - 1 - maxX;
            int clampedX = Math.Max(-minX, Math.Min(xPos, limitRight));
            
            int startY = Board.Configuration.Height - 1;
            while (startY >= 0)
            {
                if (Board.CheckCollision(relativeBlocks, new Vector2I(clampedX, startY)))
                {
                    return new Vector2I(clampedX, startY + 1);
                }
                startY--;
            }
            return new Vector2I(clampedX, 0);
        }

        public class HistoryState
        {
            public CellState[,] GridCopy = new CellState[0, 0];
            public TetrominoType? HeldPiece;
            public bool CanSwap;
            public bool HasActivePiece;
            public TetrominoType ActivePieceType;
            public Vector2I ActivePiecePosition;
            public RotationState ActivePieceRotation;
            public List<TetrominoType> PieceQueue = new();
            public float FallTimer;
            public float LockDelayTimer;
        }
    }
}
