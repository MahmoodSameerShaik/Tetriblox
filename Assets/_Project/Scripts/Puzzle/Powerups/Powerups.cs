using System;
using System.Collections.Generic;
using Tetriblox.Gameplay;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Puzzle.Powerups
{
    /// <summary>
    /// Base class representing custom booster powers that alter active grids or piece queues.
    /// Extensible for adding new powerups without modifying core engine logic.
    /// </summary>
    public abstract class Powerup
    {
        /// <summary>
        /// Gets the distinct identifier name for this booster power.
        /// </summary>
        public abstract string PowerupId { get; }

        /// <summary>
        /// Executes the powerup's specific logic.
        /// </summary>
        /// <param name="engine">Gameplay engine reference.</param>
        /// <param name="eventBus">System event bus.</param>
        /// <returns>True if execution succeeded, false if disallowed.</returns>
        public abstract bool Activate(GameEngine engine, IEventBus eventBus);
    }

    public class UndoPowerup : Powerup
    {
        public override string PowerupId => "Undo";
        public override bool Activate(GameEngine engine, IEventBus eventBus)
        {
            // Placeholder: Rewind last placed block or step
            eventBus.Publish(new PowerupUsedEvent("Undo"));
            return true;
        }
    }

    public class HintPowerup : Powerup
    {
        public override string PowerupId => "Hint";
        public override bool Activate(GameEngine engine, IEventBus eventBus)
        {
            // Placeholder: Suggest optimal placement coordinates
            eventBus.Publish(new PowerupUsedEvent("Hint"));
            return true;
        }
    }

    public class BombPowerup : Powerup
    {
        public override string PowerupId => "Bomb";
        public override bool Activate(GameEngine engine, IEventBus eventBus)
        {
            // Placeholder: Clear central grid cells in radius
            eventBus.Publish(new PowerupUsedEvent("Bomb"));
            return true;
        }
    }

    public class LaserPowerup : Powerup
    {
        public override string PowerupId => "Laser";
        public override bool Activate(GameEngine engine, IEventBus eventBus)
        {
            // Placeholder: Vaporize bottom-most row of grid cells
            eventBus.Publish(new PowerupUsedEvent("Laser"));
            return true;
        }
    }

    public class MagnetPowerup : Powerup
    {
        public override string PowerupId => "Magnet";
        public override bool Activate(GameEngine engine, IEventBus eventBus)
        {
            // Placeholder: Pull floating blocks downwards, compacting layout gaps
            eventBus.Publish(new PowerupUsedEvent("Magnet"));
            return true;
        }
    }

    /// <summary>
    /// Governs registrations and activations of booster powers.
    /// </summary>
    public class PowerupManager
    {
        private readonly GameEngine _engine;
        private readonly IEventBus _eventBus;
        private readonly ITetribloxLogger _logger;
        private readonly Dictionary<string, Powerup> _powerups = new();

        public PowerupManager(GameEngine engine, IEventBus eventBus, ITetribloxLogger logger)
        {
            _engine = engine;
            _eventBus = eventBus;
            _logger = logger;

            // Register standard stubs
            RegisterPowerup(new UndoPowerup());
            RegisterPowerup(new HintPowerup());
            RegisterPowerup(new BombPowerup());
            RegisterPowerup(new LaserPowerup());
            RegisterPowerup(new MagnetPowerup());
        }

        /// <summary>
        /// Registers a new custom powerup instance.
        /// </summary>
        public void RegisterPowerup(Powerup powerup)
        {
            if (powerup == null) return;
            _powerups[powerup.PowerupId] = powerup;
            _logger.Log(LogSeverity.Verbose, $"Registered booster powerup: {powerup.PowerupId}", "POWERUPS");
        }

        /// <summary>
        /// Attempts to activate a powerup by its identifier key.
        /// </summary>
        public bool TryUsePowerup(string id)
        {
            if (!_powerups.TryGetValue(id, out var p))
            {
                _logger.Log(LogSeverity.Warning, $"Powerup {id} is not registered.", "POWERUPS");
                return false;
            }

            bool success = p.Activate(_engine, _eventBus);
            if (success)
            {
                _logger.Log(LogSeverity.Info, $"Booster powerup '{id}' activated successfully.", "POWERUPS");
            }
            return success;
        }
    }
}
