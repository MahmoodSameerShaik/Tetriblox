using System.Collections.Generic;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Infrastructure.Events;

namespace Tetriblox.Puzzle.Boosters
{
    public class BoosterManager
    {
        private readonly IEventBus _eventBus;
        private readonly IInventoryService _inventory;
        private readonly Dictionary<string, IBoosterCommand> _commands = new();
        private IBoosterCommand? _activeCommand;

        public bool IsTargetMode => _activeCommand != null && (_activeCommand.BoosterId == "Hammer" || _activeCommand.BoosterId == "Bomb");
        public string? ActiveBoosterId => _activeCommand?.BoosterId;

        public BoosterManager(IEventBus eventBus, IInventoryService inventory)
        {
            _eventBus = eventBus;
            _inventory = inventory;

            // Register default commands
            RegisterCommand(new HammerCommand(_eventBus, _inventory));
            RegisterCommand(new BombCommand(_eventBus, _inventory));
            RegisterCommand(new ShuffleQueueCommand(_eventBus, _inventory));
            RegisterCommand(new FreezeTimeCommand(_eventBus, _inventory));
            RegisterCommand(new HintCommand(_eventBus, _inventory));
            RegisterCommand(new UndoCommand(_eventBus, _inventory));

            // Subscribe to targeting selection feedback
            _eventBus.Subscribe<CellClickedEvent>(OnCellClicked);
            _eventBus.Subscribe<TargetModeEvent>(OnTargetModeChanged);
        }

        public void Dispose()
        {
            _eventBus.Unsubscribe<CellClickedEvent>(OnCellClicked);
            _eventBus.Unsubscribe<TargetModeEvent>(OnTargetModeChanged);
        }

        public void RegisterCommand(IBoosterCommand cmd)
        {
            _commands[cmd.BoosterId] = cmd;
        }

        public bool CanUseBooster(string id)
        {
            return _commands.TryGetValue(id, out var cmd) && cmd.CanExecute();
        }

        public bool TryUseBooster(string id)
        {
            if (!_commands.TryGetValue(id, out var cmd)) return false;

            if (_activeCommand != null)
            {
                var prevId = _activeCommand.BoosterId;
                _activeCommand.Cancel();
                if (prevId == id)
                {
                    _activeCommand = null;
                    return true; // Clicking the active booster toggles/cancels it
                }
            }

            if (cmd.CanExecute())
            {
                _activeCommand = cmd;
                _activeCommand.Execute();
                return true;
            }
            return false;
        }

        public void CancelActive()
        {
            if (_activeCommand != null)
            {
                _activeCommand.Cancel();
                _activeCommand = null;
            }
        }

        private void OnTargetModeChanged(TargetModeEvent evt)
        {
            if (!evt.IsActive)
            {
                _activeCommand = null;
            }
        }

        private void OnCellClicked(CellClickedEvent evt)
        {
            if (_activeCommand == null) return;

            string id = _activeCommand.BoosterId;
            if (id == "Hammer")
            {
                _eventBus.Publish(new ExecuteTargetedBoosterEvent("Hammer", evt.Position));
                _inventory.ConsumeBooster("Hammer");
                CancelActive();
            }
            else if (id == "Bomb")
            {
                _eventBus.Publish(new ExecuteTargetedBoosterEvent("Bomb", evt.Position));
                _inventory.ConsumeBooster("Bomb");
                CancelActive();
            }
        }
    }

    public class CellClickedEvent : IEvent
    {
        public Vector2I Position { get; }
        public CellClickedEvent(Vector2I pos) => Position = pos;
    }

    public class ExecuteTargetedBoosterEvent : IEvent
    {
        public string BoosterId { get; }
        public Vector2I TargetPosition { get; }
        public ExecuteTargetedBoosterEvent(string id, Vector2I pos)
        {
            BoosterId = id;
            TargetPosition = pos;
        }
    }
}
