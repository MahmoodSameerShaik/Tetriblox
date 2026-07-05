using UnityEngine;
using Tetriblox.Infrastructure;
using Tetriblox.Infrastructure.DI;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.State;
using Tetriblox.Services;
using Tetriblox.Services.Save;
using Tetriblox.Gameplay.Random;
using Tetriblox.Gameplay;
using Tetriblox.Puzzle;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Powerups;
using Tetriblox.Presentation.Theme;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// The application entry point (Composition Root). 
    /// Instantiated once at startup to coordinate dependency injections, configurations, 
    /// save loading, and boot state machine transitions.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class Bootstrapper : MonoBehaviour
    {
        private static Bootstrapper? _instance;
        private DIContainer _container = new();
        private IGameStateMachine? _stateMachine;

        private void Awake()
        {
            if (_instance != null)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            BootstrapApplication();
        }

        private void BootstrapApplication()
        {
            // 1. Initialize Logger
            ITetribloxLogger logger;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            logger = new FileLogger("tetriblox_dev.log", new DevelopmentLogger());
#else
            logger = new ReleaseLogger();
#endif
            logger.Log(LogSeverity.Info, "Bootstrapper: Starting Application Initialization Sequence.", "BOOT");

            // 2. Load Configuration
            logger.Log(LogSeverity.Verbose, "Bootstrapper: Loading configurations.", "BOOT");
            GameConfiguration config = GameConfiguration.Default; // Stubs loading configuration JSON

            // 3. Register core structures in DI Container
            _container.RegisterInstance(logger);
            _container.RegisterInstance(config);
            
            // Infrastructure
            IEventBus eventBus = new EventBus();
            _container.RegisterInstance(eventBus);
            _container.Register<IRandomProvider, DeterministicRandomProvider>();
            _container.Register<IAssetProvider, AssetManager>();

            // Services
            _container.Register<ISaveService, SaveService>();
            _container.Register<IAudioService, AudioServiceStub>();
            _container.Register<IHapticsService, HapticsServiceStub>();
            _container.Register<IAnalyticsService, AnalyticsServiceStub>();
            _container.Register<INotificationService, NotificationServiceStub>();
            _container.Register<IAdsService, AdsServiceStub>();
            _container.Register<IPurchaseService, PurchaseServiceStub>();
            _container.Register<ILocalizationService, LocalizationServiceStub>();

            // Gameplay & Puzzle Simulations
            _container.Register<GameEngine, GameEngine>();
            _container.Register<PuzzleEngine, PuzzleEngine>();

            // Economy
            _container.Register<CoinManager, CoinManager>();
            _container.Register<GemManager, GemManager>();
            _container.Register<RewardManager, RewardManager>();
            _container.Register<ShopManager, ShopManager>();
            _container.Register<PremiumManager, PremiumManager>();

            // Achievements & Powerups
            _container.Register<AchievementsManager, AchievementsManager>();
            _container.Register<PowerupManager, PowerupManager>();

            // 4. Resolve save data and execute migrations
            logger.Log(LogSeverity.Verbose, "Bootstrapper: Load save service progress.", "BOOT");
            ISaveService saveService = _container.Resolve<ISaveService>();
            saveService.Load();

            // Set volumes in config based on save settings
            config.SoundVolume = saveService.CurrentSaveData.Settings.SoundVolume;
            config.MusicVolume = saveService.CurrentSaveData.Settings.MusicVolume;

            // 5. Initialize achievements listener immediately to hook Events
            _container.Resolve<AchievementsManager>();

            // 6. Setup Game State Machine
            logger.Log(LogSeverity.Verbose, "Bootstrapper: Registering game states.", "BOOT");
            _stateMachine = new GameStateMachine(logger);
            _stateMachine.RegisterState(new BootState(logger));
            _stateMachine.RegisterState(new SplashState(logger));
            _stateMachine.RegisterState(new LoadingState(logger));
            _stateMachine.RegisterState(new MainMenuState(logger));
            _stateMachine.RegisterState(new WorldMapState(logger));
            _stateMachine.RegisterState(new GameplayState(logger));
            _stateMachine.RegisterState(new PauseState(logger));
            _stateMachine.RegisterState(new VictoryState(logger));
            _stateMachine.RegisterState(new RewardsState(logger));
            _stateMachine.RegisterState(new SettingsState(logger));
            _stateMachine.RegisterState(new StoreState(logger));

            _container.RegisterInstance(_stateMachine);

            // 7. Transition to Initial State
            _stateMachine.TransitionTo<BootState>();
            
            // Execute bootloader scenes sequence
            ExecuteStartupSequence();
        }

        private void ExecuteStartupSequence()
        {
            _stateMachine?.TransitionTo<SplashState>();
            // Here, fake a loading delay to splash, then go loading state, then main menu
            _stateMachine?.TransitionTo<MainMenuState>();
        }

        /// <summary>
        /// Retrieves the DIContainer containing all resolved services.
        /// </summary>
        public DIContainer Container => _container;
    }
}
