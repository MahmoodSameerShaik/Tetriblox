using System;
using System.Collections.Generic;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Puzzle.BoardEntities;
using Tetriblox.Puzzle.Bosses;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Obstacles;
using UnityEngine;

namespace Tetriblox.Puzzle.Triggers
{
    /// <summary>
    /// Event fired when a collectible item is picked up.
    /// </summary>
    public class CollectiblePickedEvent : IEvent
    {
        public string CollectibleId { get; }
        public CollectiblePickedEvent(string id) => CollectibleId = id;
    }

    /// <summary>
    /// Coordinates level triggers and actions dynamically from JSON configurations.
    /// </summary>
    public class TriggerSystem
    {
        private readonly Gameplay.Board.Board _board;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        
        private List<LevelTriggerConfig> _configs = new();
        private int _turnCount;
        private int _bossHp;
        private Dictionary<Vector2I, bool> _activeSwitches = new();

        public Action<string, Vector2I, InitialBlockData>? OnSpawnEntityRequired;
        public Action<string, Vector2I>? OnRemoveEntityRequired;
        public Action<string>? OnPlayAnimationRequired;

        public TriggerSystem(Gameplay.Board.Board board, IEventBus eventBus, ITetribloxLogger logger)
        {
            _board = board;
            _eventBus = eventBus;
            _logger = logger;

            _eventBus.Subscribe<TurnFinishedEvent>(OnTurnFinished);
            _eventBus.Subscribe<PieceLockedEvent>(OnPieceLocked);
            _eventBus.Subscribe<DestroyObstacleObjectiveEvent>(OnObstacleDestroyed);
            _eventBus.Subscribe<CollectiblePickedEvent>(OnCollectiblePicked);
            _eventBus.Subscribe<SwitchActivatedEvent>(OnSwitchActivated);
            _eventBus.Subscribe<BossHpChangedEvent>(OnBossHpChanged);
        }

        public void Dispose()
        {
            _eventBus.Unsubscribe<TurnFinishedEvent>(OnTurnFinished);
            _eventBus.Unsubscribe<PieceLockedEvent>(OnPieceLocked);
            _eventBus.Unsubscribe<DestroyObstacleObjectiveEvent>(OnObstacleDestroyed);
            _eventBus.Unsubscribe<CollectiblePickedEvent>(OnCollectiblePicked);
            _eventBus.Unsubscribe<SwitchActivatedEvent>(OnSwitchActivated);
            _eventBus.Unsubscribe<BossHpChangedEvent>(OnBossHpChanged);
        }

        private void OnSwitchActivated(SwitchActivatedEvent evt) => UpdateSwitchState(evt.Position, evt.IsActive);
        private void OnBossHpChanged(BossHpChangedEvent evt) => UpdateBossHp(evt.CurrentHp);

        public void LoadTriggers(List<LevelTriggerConfig> triggers, int initialBossHp)
        {
            _configs = triggers ?? new List<LevelTriggerConfig>();
            _turnCount = 0;
            _bossHp = initialBossHp;
            _activeSwitches.Clear();
        }

        public void UpdateBossHp(int newHp)
        {
            if (_bossHp != newHp)
            {
                _bossHp = newHp;
                EvaluateTriggers("BossHpChanged");
            }
        }

        public void UpdateSwitchState(Vector2I pos, bool isActive)
        {
            _activeSwitches[pos] = isActive;
            if (isActive)
            {
                _logger.Log(LogSeverity.Verbose, $"Switch activated at {pos}", "TRIGGER");
                EvaluateTriggers("SwitchActivated", pos);
            }
        }

        private void OnTurnFinished(TurnFinishedEvent evt)
        {
            _turnCount++;
            EvaluateTriggers("TurnCount");
        }

        private void OnPieceLocked(PieceLockedEvent evt)
        {
            EvaluateTriggers("PieceLocked");
        }

        private void OnObstacleDestroyed(DestroyObstacleObjectiveEvent evt)
        {
            EvaluateTriggers("BlockDestroyed", valueStr: evt.ObstacleType);
        }

        private void OnCollectiblePicked(CollectiblePickedEvent evt)
        {
            EvaluateTriggers("CollectiblePicked", valueStr: evt.CollectibleId);
        }

        private void EvaluateTriggers(string conditionType, Vector2I? switchPos = null, string valueStr = "")
        {
            foreach (var trigger in _configs)
            {
                if (!trigger.ConditionType.Equals(conditionType, StringComparison.OrdinalIgnoreCase)) continue;

                bool conditionMet = false;

                switch (conditionType)
                {
                    case "TurnCount":
                        conditionMet = (_turnCount == trigger.ConditionVal);
                        break;

                    case "BlockDestroyed":
                        conditionMet = trigger.ConditionItem.Equals(valueStr, StringComparison.OrdinalIgnoreCase);
                        break;

                    case "SwitchActivated":
                        if (switchPos.HasValue)
                        {
                            conditionMet = (switchPos.Value.X == trigger.SwitchX && switchPos.Value.Y == trigger.SwitchY);
                        }
                        break;

                    case "CollectiblePicked":
                        conditionMet = trigger.ConditionItem.Equals(valueStr, StringComparison.OrdinalIgnoreCase);
                        break;

                    case "BossHpChanged":
                        conditionMet = (_bossHp <= trigger.ConditionVal);
                        break;

                    case "PieceLocked":
                        conditionMet = true; // Trigger actions on every piece lock
                        break;
                }

                if (conditionMet)
                {
                    ExecuteAction(trigger);
                }
            }
        }

        private void ExecuteAction(LevelTriggerConfig trigger)
        {
            _logger.Log(LogSeverity.Info, $"Trigger executing Action: {trigger.ActionType}", "TRIGGER");

            switch (trigger.ActionType)
            {
                case "SpawnObstacle":
                    Vector2I spawnPos = new Vector2I(trigger.ActionX, trigger.ActionY);
                    InitialBlockData data = new InitialBlockData
                    {
                        X = spawnPos.X,
                        Y = spawnPos.Y,
                        Type = trigger.ActionItem,
                        Integrity = trigger.ActionVal > 0 ? trigger.ActionVal : 1
                    };
                    OnSpawnEntityRequired?.Invoke(trigger.ActionItem, spawnPos, data);
                    break;

                case "SpawnCollectible":
                    Vector2I collectiblePos = new Vector2I(trigger.ActionX, trigger.ActionY);
                    InitialBlockData collectibleData = new InitialBlockData
                    {
                        X = collectiblePos.X,
                        Y = collectiblePos.Y,
                        Type = "CollectibleTile",
                        Group = trigger.ActionItem // Collectible definition id
                    };
                    OnSpawnEntityRequired?.Invoke("CollectibleTile", collectiblePos, collectibleData);
                    break;

                case "RemoveObstacle":
                    Vector2I removePos = new Vector2I(trigger.ActionX, trigger.ActionY);
                    OnRemoveEntityRequired?.Invoke(trigger.ActionItem, removePos);
                    break;

                case "OpenGate":
                    Vector2I gatePos = new Vector2I(trigger.ActionX, trigger.ActionY);
                    OnRemoveEntityRequired?.Invoke("LockedBlock", gatePos);
                    break;

                case "ActivateLaser":
                    _eventBus.Publish(new LaserFireRequestEvent(new Vector2I(trigger.ActionX, trigger.ActionY), trigger.ActionItem, trigger.ActionVal));
                    break;

                case "ChangeEnvironment":
                    _eventBus.Publish(new ChangeEnvironmentEvent(trigger.ActionItem, true));
                    break;

                case "PlayAnimation":
                    OnPlayAnimationRequired?.Invoke(trigger.ActionItem);
                    break;

                case "WinGame":
                    _eventBus.Publish(new VictoryEvent(1000));
                    break;

                case "LoseGame":
                    _eventBus.Publish(new FailureEvent("Failed: Trigger condition triggered defeat."));
                    break;
            }
        }
    }

    public class LaserFireRequestEvent : IEvent
    {
        public Vector2I EmitterPosition { get; }
        public string Direction { get; }
        public int Range { get; }

        public LaserFireRequestEvent(Vector2I pos, string dir, int range)
        {
            EmitterPosition = pos;
            Direction = dir;
            Range = range;
        }
    }

    public class ChangeEnvironmentEvent : IEvent
    {
        public string ModifierType { get; }
        public bool IsActive { get; }

        public ChangeEnvironmentEvent(string type, bool active)
        {
            ModifierType = type;
            IsActive = active;
        }
    }
}
