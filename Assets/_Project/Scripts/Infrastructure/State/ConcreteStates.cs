using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Infrastructure.State
{
    /// <summary>
    /// Base class for concrete game states providing logger access.
    /// </summary>
    public abstract class BaseGameState : IGameState
    {
        protected readonly ITetribloxLogger Logger;

        protected BaseGameState(ITetribloxLogger logger)
        {
            Logger = logger;
        }

        /// <inheritdoc />
        public virtual void Enter()
        {
            Logger.Log(LogSeverity.Verbose, $"{GetType().Name} Enter", "STATE");
        }

        /// <inheritdoc />
        public virtual void Exit()
        {
            Logger.Log(LogSeverity.Verbose, $"{GetType().Name} Exit", "STATE");
        }
    }

    /// <summary>Bootstrapping state.</summary>
    public class BootState : BaseGameState { public BootState(ITetribloxLogger l) : base(l) {} }

    /// <summary>Splash screen state.</summary>
    public class SplashState : BaseGameState { public SplashState(ITetribloxLogger l) : base(l) {} }

    /// <summary>Asset/Scene loading state.</summary>
    public class LoadingState : BaseGameState { public LoadingState(ITetribloxLogger l) : base(l) {} }

    /// <summary>Main Menu state.</summary>
    public class MainMenuState : BaseGameState { public MainMenuState(ITetribloxLogger l) : base(l) {} }

    /// <summary>World Map state.</summary>
    public class WorldMapState : BaseGameState { public WorldMapState(ITetribloxLogger l) : base(l) {} }

    /// <summary>Active Gameplay state.</summary>
    public class GameplayState : BaseGameState { public GameplayState(ITetribloxLogger l) : base(l) {} }

    /// <summary>Pause screen state.</summary>
    public class PauseState : BaseGameState { public PauseState(ITetribloxLogger l) : base(l) {} }

    /// <summary>Victory transition state.</summary>
    public class VictoryState : BaseGameState { public VictoryState(ITetribloxLogger l) : base(l) {} }

    /// <summary>Level rewards presentation state.</summary>
    public class RewardsState : BaseGameState { public RewardsState(ITetribloxLogger l) : base(l) {} }

    /// <summary>System Settings screen state.</summary>
    public class SettingsState : BaseGameState { public SettingsState(ITetribloxLogger l) : base(l) {} }

    /// <summary>In-game cosmetic/resource Store state.</summary>
    public class StoreState : BaseGameState { public StoreState(ITetribloxLogger l) : base(l) {} }
}
