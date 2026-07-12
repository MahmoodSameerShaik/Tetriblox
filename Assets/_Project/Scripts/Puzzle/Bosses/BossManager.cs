using System;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Obstacles;

namespace Tetriblox.Puzzle.Bosses
{
    /// <summary>Fires whenever the active boss's HP changes, for presentation (health bar) and
    /// TriggerSystem (which independently subscribes to forward into its existing UpdateBossHp/
    /// "BossHpChanged" condition, the same decoupled pattern SwitchActivatedEvent already uses).</summary>
    public class BossHpChangedEvent : IEvent
    {
        public int CurrentHp { get; }
        public int MaxHp { get; }

        /// <summary>Empty for older callers - only BossManager's own publishes populate this.</summary>
        public string BossType { get; }

        public BossHpChangedEvent(int currentHp, int maxHp, string bossType = "")
        {
            CurrentHp = currentHp;
            MaxHp = maxHp;
            BossType = bossType;
        }
    }

    /// <summary>Fires when the active boss's HP reaches zero.</summary>
    public class BossDefeatedEvent : IEvent
    {
        public string BossType { get; }
        public BossDefeatedEvent(string bossType) => BossType = bossType;
    }

    /// <summary>
    /// Owns the active boss for a level: places its BossCoreBlock, ticks its behaviour each turn,
    /// and tracks HP from the damage it takes. Constructed alongside PuzzleEngine's other managers.
    /// </summary>
    public class BossManager
    {
        private static readonly Vector2I BossPosition = new(4, 19); // Fixed top-center of a standard 10x20 board

        private readonly Gameplay.Board.Board _board;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;

        private IBossBehaviour? _behaviour;
        private readonly BossHealth _health = new();
        private int _turnCount;
        private int _actionInterval;
        private bool _hasActiveBoss;

        /// <summary>Wired by PuzzleEngine to the same board-mutation path TriggerSystem uses.</summary>
        public Action<string, Vector2I, InitialBlockData>? OnSpawnEntityRequired;

        public bool HasActiveBoss => _hasActiveBoss;
        public BossHealth Health => _health;

        public BossManager(Gameplay.Board.Board board, IEventBus eventBus, ITetribloxLogger logger)
        {
            _board = board;
            _eventBus = eventBus;
            _logger = logger;

            _eventBus.Subscribe<TurnFinishedEvent>(OnTurnFinished);
            _eventBus.Subscribe<ObstacleDamagedEvent>(OnObstacleDamaged);
        }

        public void Dispose()
        {
            _eventBus.Unsubscribe<TurnFinishedEvent>(OnTurnFinished);
            _eventBus.Unsubscribe<ObstacleDamagedEvent>(OnObstacleDamaged);
        }

        /// <summary>
        /// Places the boss's core and starts its behaviour. No-op if bossConfig has no BossType set
        /// (the vast majority of levels today, matching existing world 1-8 content).
        /// </summary>
        public void LoadBoss(BossConfig? bossConfig)
        {
            _hasActiveBoss = false;
            _behaviour = null;
            _turnCount = 0;

            if (bossConfig == null || string.IsNullOrEmpty(bossConfig.BossType)) return;

            _behaviour = BossBehaviourRegistry.Get(bossConfig.BossType);
            if (_behaviour == null)
            {
                _logger.Log(LogSeverity.Warning, $"Unknown BossType '{bossConfig.BossType}' - no boss spawned.", "BOSS");
                return;
            }

            int maxHp = bossConfig.MaxHp > 0 ? bossConfig.MaxHp : 10;
            _actionInterval = bossConfig.ActionInterval > 0 ? bossConfig.ActionInterval : 3;
            _health.Initialize(maxHp);
            _hasActiveBoss = true;

            if (_board.IsWithinBounds(BossPosition))
            {
                OnSpawnEntityRequired?.Invoke("BossCoreBlock", BossPosition, new InitialBlockData
                {
                    X = BossPosition.X,
                    Y = BossPosition.Y,
                    Type = "BossCoreBlock",
                    Integrity = maxHp
                });
            }

            _logger.Log(LogSeverity.Info, $"Boss '{bossConfig.BossType}' spawned with {maxHp} HP.", "BOSS");
            _eventBus.Publish(new BossHpChangedEvent(_health.CurrentHp, _health.MaxHp, bossConfig.BossType));
        }

        private void OnTurnFinished(TurnFinishedEvent evt)
        {
            if (!_hasActiveBoss || _behaviour == null || _health.IsDefeated) return;

            _turnCount++;
            string? spawnType = _behaviour.Evaluate(_health.CurrentHp, _health.MaxHp, _turnCount, _actionInterval);
            if (string.IsNullOrEmpty(spawnType)) return;

            Vector2I? spawnPos = FindEmptyCellInBottomRows();
            if (spawnPos.HasValue)
            {
                OnSpawnEntityRequired?.Invoke(spawnType, spawnPos.Value, new InitialBlockData
                {
                    X = spawnPos.Value.X,
                    Y = spawnPos.Value.Y,
                    Type = spawnType,
                    Integrity = 1
                });
            }
        }

        private Vector2I? FindEmptyCellInBottomRows()
        {
            int width = _board.Configuration.Width;
            for (int y = 0; y < 3 && y < _board.Configuration.Height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    var pos = new Vector2I(x, y);
                    if (!_board.GetCell(pos).IsOccupied) return pos;
                }
            }
            return null;
        }

        private void OnObstacleDamaged(ObstacleDamagedEvent evt)
        {
            if (!_hasActiveBoss || evt.ObstacleType != "BossCoreBlock") return;

            _health.SetCurrentHp(evt.NewIntegrity);
            _eventBus.Publish(new BossHpChangedEvent(_health.CurrentHp, _health.MaxHp, _behaviour?.BossType ?? string.Empty));

            if (_health.IsDefeated)
            {
                _hasActiveBoss = false;
                _logger.Log(LogSeverity.Info, "Boss defeated.", "BOSS");
                _eventBus.Publish(new BossDefeatedEvent(_behaviour?.BossType ?? string.Empty));
            }
        }
    }
}
