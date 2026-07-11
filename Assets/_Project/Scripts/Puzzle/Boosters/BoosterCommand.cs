using System;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Infrastructure.Events;

namespace Tetriblox.Puzzle.Boosters
{
    public interface IBoosterCommand
    {
        string BoosterId { get; }
        bool CanExecute();
        void Execute();
        void Preview();
        void Cancel();
    }

    public class HammerCommand : IBoosterCommand
    {
        public string BoosterId => "Hammer";
        private readonly IEventBus _eventBus;
        private readonly IInventoryService _inventory;

        public HammerCommand(IEventBus eventBus, IInventoryService inventory)
        {
            _eventBus = eventBus;
            _inventory = inventory;
        }

        public bool CanExecute()
        {
            return _inventory.CanUseBooster(BoosterId);
        }

        public void Execute()
        {
            _eventBus.Publish(new TargetModeEvent(true, BoosterId));
        }

        public void Preview()
        {
        }

        public void Cancel()
        {
            _eventBus.Publish(new TargetModeEvent(false, BoosterId));
        }
    }

    public class BombCommand : IBoosterCommand
    {
        public string BoosterId => "Bomb";
        private readonly IEventBus _eventBus;
        private readonly IInventoryService _inventory;

        public BombCommand(IEventBus eventBus, IInventoryService inventory)
        {
            _eventBus = eventBus;
            _inventory = inventory;
        }

        public bool CanExecute()
        {
            return _inventory.CanUseBooster(BoosterId);
        }

        public void Execute()
        {
            _eventBus.Publish(new TargetModeEvent(true, BoosterId));
        }

        public void Preview()
        {
        }

        public void Cancel()
        {
            _eventBus.Publish(new TargetModeEvent(false, BoosterId));
        }
    }

    public class ShuffleQueueCommand : IBoosterCommand
    {
        public string BoosterId => "Shuffle";
        private readonly IEventBus _eventBus;
        private readonly IInventoryService _inventory;

        public ShuffleQueueCommand(IEventBus eventBus, IInventoryService inventory)
        {
            _eventBus = eventBus;
            _inventory = inventory;
        }

        public bool CanExecute()
        {
            return _inventory.CanUseBooster(BoosterId);
        }

        public void Execute()
        {
            _eventBus.Publish(new ExecuteBoosterActionEvent(BoosterId));
        }

        public void Preview()
        {
        }

        public void Cancel()
        {
        }
    }

    public class FreezeTimeCommand : IBoosterCommand
    {
        public string BoosterId => "Freeze";
        private readonly IEventBus _eventBus;
        private readonly IInventoryService _inventory;

        public FreezeTimeCommand(IEventBus eventBus, IInventoryService inventory)
        {
            _eventBus = eventBus;
            _inventory = inventory;
        }

        public bool CanExecute()
        {
            return _inventory.CanUseBooster(BoosterId);
        }

        public void Execute()
        {
            _eventBus.Publish(new ExecuteBoosterActionEvent(BoosterId));
        }

        public void Preview()
        {
        }

        public void Cancel()
        {
        }
    }

    public class HintCommand : IBoosterCommand
    {
        public string BoosterId => "Hint";
        private readonly IEventBus _eventBus;
        private readonly IInventoryService _inventory;

        public HintCommand(IEventBus eventBus, IInventoryService inventory)
        {
            _eventBus = eventBus;
            _inventory = inventory;
        }

        public bool CanExecute()
        {
            return _inventory.CanUseBooster(BoosterId);
        }

        public void Execute()
        {
            _eventBus.Publish(new ExecuteBoosterActionEvent(BoosterId));
        }

        public void Preview()
        {
        }

        public void Cancel()
        {
        }
    }

    public class UndoCommand : IBoosterCommand
    {
        public string BoosterId => "Undo";
        private readonly IEventBus _eventBus;
        private readonly IInventoryService _inventory;

        public UndoCommand(IEventBus eventBus, IInventoryService inventory)
        {
            _eventBus = eventBus;
            _inventory = inventory;
        }

        public bool CanExecute()
        {
            return _inventory.CanUseBooster(BoosterId);
        }

        public void Execute()
        {
            _eventBus.Publish(new ExecuteBoosterActionEvent(BoosterId));
        }

        public void Preview()
        {
        }

        public void Cancel()
        {
        }
    }

    public class ExecuteBoosterActionEvent : IEvent
    {
        public string BoosterId { get; }
        public ExecuteBoosterActionEvent(string id) => BoosterId = id;
    }

    public class TargetModeEvent : IEvent
    {
        public bool IsActive { get; }
        public string BoosterId { get; }
        public TargetModeEvent(bool active, string boosterId = "")
        {
            IsActive = active;
            BoosterId = boosterId;
        }
    }

    public class BlockDestroyedEvent : IEvent
    {
        public Vector2I Position { get; }
        public string? ObstacleType { get; }
        public BlockDestroyedEvent(Vector2I pos, string? type)
        {
            Position = pos;
            ObstacleType = type;
        }
    }

    public class BombExplodedEvent : IEvent
    {
        public Vector2I Position { get; }
        public int DestroyedCount { get; }
        public BombExplodedEvent(Vector2I pos, int count)
        {
            Position = pos;
            DestroyedCount = count;
        }
    }

    public class QueueShuffledEvent : IEvent
    {
        public System.Collections.Generic.IReadOnlyList<Gameplay.Pieces.TetrominoType> NewQueue { get; }
        public QueueShuffledEvent(System.Collections.Generic.IReadOnlyList<Gameplay.Pieces.TetrominoType> queue) => NewQueue = queue;
    }
}
