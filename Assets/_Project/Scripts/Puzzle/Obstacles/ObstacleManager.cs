using System.Collections.Generic;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Puzzle.BoardEntities;
using Tetriblox.Puzzle.Triggers;

namespace Tetriblox.Puzzle.Obstacles
{
    /// <summary>
    /// Coordinates obstacle mutations, damage, and radius explosions in response to gameplay grid events.
    /// Decoupled from core physics loops.
    /// </summary>
    public class ObstacleManager
    {
        private readonly Gameplay.Board.Board _board;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private int _turnCount;

        public ObstacleManager(Gameplay.Board.Board board, IEventBus eventBus, ITetribloxLogger logger)
        {
            _board = board;
            _eventBus = eventBus;
            _logger = logger;

            _eventBus.Subscribe<PreLineClearedEvent>(OnPreLineCleared);
            _eventBus.Subscribe<PieceLockedEvent>(OnPieceLocked);
            _eventBus.Subscribe<TurnFinishedEvent>(OnTurnFinished);
        }

        /// <summary>
        /// Unsubscribes handlers to prevent leakages.
        /// </summary>
        public void Dispose()
        {
            _eventBus.Unsubscribe<PreLineClearedEvent>(OnPreLineCleared);
            _eventBus.Unsubscribe<PieceLockedEvent>(OnPieceLocked);
            _eventBus.Unsubscribe<TurnFinishedEvent>(OnTurnFinished);
        }

        private void OnPieceLocked(PieceLockedEvent evt)
        {
            int w = _board.Configuration.Width;
            int h = _board.Configuration.Height;
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    Vector2I pos = new Vector2I(x, y);
                    CellState cell = _board.GetCell(pos);
                    if (cell.IsOccupied && !string.IsNullOrEmpty(cell.ObstacleType))
                    {
                        BoardEntity? obs = ObstacleRegistry.Get(cell.ObstacleType);
                        if (obs != null)
                        {
                            obs.OnPieceLocked(_board, pos, ref cell, evt.AbsoluteBlocks);
                            _board.SetCell(pos, cell);
                        }
                    }
                }
            }
        }

        private void OnTurnFinished(TurnFinishedEvent evt)
        {
            _turnCount++;
            int w = _board.Configuration.Width;
            int h = _board.Configuration.Height;
            List<(Vector2I Pos, string Type)> entities = new();
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    Vector2I pos = new Vector2I(x, y);
                    CellState cell = _board.GetCell(pos);
                    if (cell.IsOccupied && !string.IsNullOrEmpty(cell.ObstacleType))
                    {
                        entities.Add((pos, cell.ObstacleType));
                    }
                }
            }

            foreach (var entity in entities)
            {
                CellState cell = _board.GetCell(entity.Pos);
                if (cell.IsOccupied && cell.ObstacleType == entity.Type)
                {
                    BoardEntity? obs = ObstacleRegistry.Get(cell.ObstacleType);
                    if (obs != null)
                    {
                        obs.OnTurnFinished(_board, entity.Pos, ref cell, _turnCount);
                        if (_board.GetCell(entity.Pos).ObstacleType == entity.Type)
                        {
                            _board.SetCell(entity.Pos, cell);
                        }
                    }
                }
            }

            // Drain collectible pickups reported by CollectibleTile the same way switch states are.
            if (_board.PendingCollectiblePickups.Count > 0)
            {
                foreach (string collectibleId in _board.PendingCollectiblePickups)
                {
                    _eventBus.Publish(new CollectiblePickedEvent(collectibleId));
                }
                _board.PendingCollectiblePickups.Clear();
            }

            // Drain switch-state changes reported by SwitchTile (board entities have no direct
            // event bus access) and publish them for TriggerSystem/etc. to consume.
            if (_board.PendingSwitchStates.Count > 0)
            {
                foreach (var (pos, active) in _board.PendingSwitchStates)
                {
                    _eventBus.Publish(new SwitchActivatedEvent(pos, active));
                }
                _board.PendingSwitchStates.Clear();
            }
        }

        private void OnPreLineCleared(PreLineClearedEvent evt)
        {
            _logger.Log(LogSeverity.Verbose, "ObstacleManager processing pre-line-clear damage.", "PUZZLE");
            
            HashSet<Vector2I> processedAdjacent = new();

            // 1. Process damage to cells adjacent to cleared rows
            foreach (int y in evt.RowIndices)
            {
                for (int x = 0; x < _board.Configuration.Width; x++)
                {
                    // Scan four cardinal directions around the cell being cleared
                    CheckAndDamageAdjacent(new Vector2I(x, y), new Vector2I(-1, 0), processedAdjacent); // Left
                    CheckAndDamageAdjacent(new Vector2I(x, y), new Vector2I(1, 0), processedAdjacent);  // Right
                    CheckAndDamageAdjacent(new Vector2I(x, y), new Vector2I(0, -1), processedAdjacent); // Down
                    CheckAndDamageAdjacent(new Vector2I(x, y), new Vector2I(0, 1), processedAdjacent);  // Up
                }
            }

            // 2. Trigger explosion/cleared behaviors for obstacles inside the cleared rows themselves
            foreach (int y in evt.RowIndices)
            {
                for (int x = 0; x < _board.Configuration.Width; x++)
                {
                    Vector2I pos = new Vector2I(x, y);
                    CellState cell = _board.GetCell(pos);
                    if (cell.IsOccupied && !string.IsNullOrEmpty(cell.ObstacleType))
                    {
                        string originalType = cell.ObstacleType;
                        BoardEntity? obs = ObstacleRegistry.Get(originalType);
                        if (obs != null)
                        {
                            _logger.Log(LogSeverity.Verbose, $"Obstacle cleared: {originalType} at {pos}", "PUZZLE");
                            
                            // Let the obstacle modify its cell (e.g. detonate bomb)
                            obs.OnCleared(_board, pos, ref cell);
                            _board.SetCell(pos, cell);

                            // Notify objective listeners of the destruction of this obstacle type
                            _eventBus.Publish(new DestroyObstacleObjectiveEvent(originalType, pos));
                        }
                    }
                }
            }
        }

        private void CheckAndDamageAdjacent(Vector2I origin, Vector2I direction, HashSet<Vector2I> processed)
        {
            Vector2I target = origin + direction;
            if (!_board.IsWithinBounds(target) || processed.Contains(target)) return;

            CellState cell = _board.GetCell(target);
            if (cell.IsOccupied && !string.IsNullOrEmpty(cell.ObstacleType))
            {
                string originalType = cell.ObstacleType;
                BoardEntity? obs = ObstacleRegistry.Get(originalType);
                if (obs != null)
                {
                    processed.Add(target);
                    int prevIntegrity = cell.Integrity;
                    
                    obs.OnLineClearedAdjacent(_board, target, ref cell);
                    _board.SetCell(target, cell);

                    if (prevIntegrity != cell.Integrity)
                    {
                        _logger.Log(LogSeverity.Verbose, $"Obstacle damaged: {originalType} at {target} ({prevIntegrity} -> {cell.Integrity})", "PUZZLE");
                        _eventBus.Publish(new ObstacleDamagedEvent(originalType, target, cell.Integrity));

                        if (cell.Integrity <= 0)
                        {
                            _eventBus.Publish(new DestroyObstacleObjectiveEvent(originalType, target));
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Event used to report obstacle destruction to the ObjectiveManager.
    /// </summary>
    public class DestroyObstacleObjectiveEvent : IEvent
    {
        public string ObstacleType { get; }
        public Vector2I Position { get; }
        public DestroyObstacleObjectiveEvent(string type, Vector2I position = default)
        {
            ObstacleType = type;
            Position = position;
        }
    }

    /// <summary>
    /// Fires whenever an obstacle's Integrity changes from line-clear-adjacent damage
    /// (not just full destruction, unlike DestroyObstacleObjectiveEvent). Used by BossManager
    /// to track incremental boss HP loss.
    /// </summary>
    public class ObstacleDamagedEvent : IEvent
    {
        public string ObstacleType { get; }
        public Vector2I Position { get; }
        public int NewIntegrity { get; }

        public ObstacleDamagedEvent(string obstacleType, Vector2I position, int newIntegrity)
        {
            ObstacleType = obstacleType;
            Position = position;
            NewIntegrity = newIntegrity;
        }
    }
}
