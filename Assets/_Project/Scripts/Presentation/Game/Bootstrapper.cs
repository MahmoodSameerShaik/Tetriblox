using UnityEngine;
using UnityEngine.SceneManagement;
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
using Tetriblox.Presentation.Theme;
using Tetriblox.Puzzle.Boosters;
using Tetriblox.Puzzle.Levels;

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
        private IAnalyticsService? _analyticsService;
        private float _sessionStartRealtime;

        private void Awake()
        {
            if (_instance != null)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            DontDestroyOnLoad(gameObject);

            // Sprint 14: wired first, before anything else, so even a boot-time exception gets
            // captured. Purely observational (subscribes to log/exception events) - cannot affect
            // gameplay or boot behavior.
            CrashReporter.Initialize();

            // Sprint 14: sync to the display's native refresh rate (60/90/120Hz) instead of
            // Unity's uncustomized default (which caps well below 90/120Hz on many mobile
            // platforms) - purely a rendering-smoothness change. Gameplay timing (gravity, lock
            // delay, boosters) is already driven by Time.deltaTime/Time.time, which adapts to
            // whatever frame rate actually renders, so this cannot change gameplay behavior.
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;

            BootstrapApplication();
        }

        private void BootstrapApplication()
        {
            // Sprint 14: the brief asks for staged init (Save/Config/Services/Economy/Themes/Audio/
            // Gameplay). A real deferred/async loader was deliberately descoped - this is the single
            // highest-blast-radius file in the app (nothing runs if this fails), and the DI
            // container's resolution order is dependency-driven, not arbitrary, so reordering it
            // risks a subtle resolution-order bug for a readability-only win. What follows is the
            // exact same synchronous sequence as before, just organized into clearly labeled regions
            // so each stage is easy to find - not a behavior change.
            try
            {
                BootstrapApplicationInternal();
            }
            catch (System.Exception ex)
            {
                // Logged via ITetribloxLogger.LogException, which already forwards to
                // Debug.LogException in editor/dev builds (DevelopmentLogger) - CrashReporter (once
                // initialized) observes that through Application.logMessageReceived, so a boot
                // failure is diagnosable instead of a silent black screen. Fall back to a bare
                // ReleaseLogger call if the container's own logger isn't registered yet.
                if (_container != null)
                {
                    try
                    {
                        var loggerFallback = _container.Resolve<ITetribloxLogger>();
                        loggerFallback.LogException(ex, "Bootstrap failed - application cannot start.", "BOOT");
                        return;
                    }
                    catch { /* logger itself wasn't registered yet - fall through */ }
                }
                Debug.LogException(ex);
            }
        }

        private void BootstrapApplicationInternal()
        {
            // ───────────────────────── STAGE: CONFIG ─────────────────────────
            // Logger + GameConfiguration must exist before anything else can register/log.
            ITetribloxLogger logger;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            logger = new FileLogger("tetriblox_dev.log", new DevelopmentLogger());
#else
            logger = new ReleaseLogger();
#endif
            logger.Log(LogSeverity.Info, "Bootstrapper: Starting Application Initialization Sequence.", "BOOT");

            // Debug-only FPS/frame-time/memory overlay - internally gates its own visibility to
            // Editor/development builds/admin-forced, so this call is safe to leave in every build.
            Tetriblox.Presentation.Diagnostics.PerformanceMonitor.GetOrCreate();

            // Side-effect-free classification only (no settings are mutated) - safe to run
            // unconditionally. QualityManager.Apply() is deliberately NOT called here; see its
            // own doc comment for why.
            DeviceProfile.DetectIfNeeded();

            logger.Log(LogSeverity.Verbose, "Bootstrapper: Loading configurations.", "BOOT");
            GameConfiguration config = GameConfiguration.LoadFromResources(logger);

            _container.RegisterInstance(logger);
            _container.RegisterInstance(config);

            // Infrastructure
            IEventBus eventBus = new EventBus(logger);
            _container.RegisterInstance(eventBus);
            _container.Register<IRandomProvider, DeterministicRandomProvider>();
            _container.Register<IAssetProvider, AssetManager>();

            // ──────────────────────── STAGE: SERVICES ────────────────────────
            _container.Register<ISaveService, SaveService>();
            _container.Register<IAudioService, AudioServiceStub>();
            _container.Register<IHapticsService, HapticsServiceStub>();
            _container.Register<IAnalyticsService, AnalyticsServiceStub>();
            _container.Register<INotificationService, NotificationServiceStub>();
            _container.Register<IAdsService, AdsServiceStub>();
            _container.Register<IPurchaseService, PurchaseServiceStub>();
            // Sprint 15: real JSON-backed localization backend, replacing the identity-passthrough stub.
            _container.Register<ILocalizationService, JsonLocalizationService>();

            // Sprint 13 Phase 1: online service framework (local/offline defaults - no SDK/backend integrated)
            _container.Register<ICloudSaveService, LocalCloudSaveService>();
            _container.Register<IAuthenticationService, LocalAuthenticationService>();
            _container.Register<ILeaderboardService, LocalLeaderboardService>();
            _container.Register<IRemoteConfigService, LocalRemoteConfigService>();
            _container.Register<ILiveEventService, LocalLiveEventService>();
            _container.Register<RemoteConfigManager, RemoteConfigManager>();

            // ──────────────────────── STAGE: GAMEPLAY ────────────────────────
            // (simulation/engine registrations - actual gameplay only starts once the state
            // machine transitions into GameplayState later, at the end of this method)
            _container.Register<GameEngine, GameEngine>();
            _container.Register<PuzzleEngine, PuzzleEngine>();
            _container.Register<Tetriblox.Gameplay.ReplayRecorder, Tetriblox.Gameplay.ReplayRecorder>();
            _container.Register<WorldLoader, WorldLoader>();

            // ──────────────────────── STAGE: ECONOMY ─────────────────────────
            _container.Register<CoinManager, CoinManager>();
            _container.Register<GemManager, GemManager>();
            _container.Register<RewardManager, RewardManager>();
            _container.Register<ShopManager, ShopManager>();
            _container.Register<PremiumManager, PremiumManager>();

            // Sprint 8 Services
            _container.Register<Tetriblox.Puzzle.Economy.RewardService, Tetriblox.Puzzle.Economy.RewardService>();
            _container.Register<Tetriblox.Puzzle.Economy.WelcomeBackService, Tetriblox.Puzzle.Economy.WelcomeBackService>();
            _container.Register<Tetriblox.Puzzle.Economy.ChestManager, Tetriblox.Puzzle.Economy.ChestManager>();
            _container.Register<Tetriblox.Puzzle.Economy.DailyRewardManager, Tetriblox.Puzzle.Economy.DailyRewardManager>();
            _container.Register<Tetriblox.Puzzle.Economy.BoosterShopManager, Tetriblox.Puzzle.Economy.BoosterShopManager>();
            _container.Register<Tetriblox.Puzzle.Missions.AchievementManager, Tetriblox.Puzzle.Missions.AchievementManager>();
            _container.Register<Tetriblox.Puzzle.Missions.MissionManager, Tetriblox.Puzzle.Missions.MissionManager>();

            // Sprint 11 Phase 1: Daily/Weekly challenges + statistics
            _container.Register<Tetriblox.Puzzle.Challenges.DailyChallengeManager, Tetriblox.Puzzle.Challenges.DailyChallengeManager>();
            _container.Register<Tetriblox.Puzzle.Challenges.WeeklyChallengeManager, Tetriblox.Puzzle.Challenges.WeeklyChallengeManager>();
            _container.Register<Tetriblox.Puzzle.Statistics.PlayerStatisticsTracker, Tetriblox.Puzzle.Statistics.PlayerStatisticsTracker>();

            // Achievements & Boosters
            _container.Register<AchievementsManager, AchievementsManager>();
            _container.Register<IInventoryService, InventoryService>();
            _container.Register<BoosterManager, BoosterManager>();

            // ─────────────────────────── STAGE: SAVE ─────────────────────────
            logger.Log(LogSeverity.Verbose, "Bootstrapper: Load save service progress.", "BOOT");
            ISaveService saveService = _container.Resolve<ISaveService>();
            saveService.Load();

            // Set volumes in config based on save settings
            config.SoundVolume = saveService.CurrentSaveData.Settings.SoundVolume;
            config.MusicVolume = saveService.CurrentSaveData.Settings.MusicVolume;

            // ─────────────────────────── STAGE: THEMES ───────────────────────
            // Sprint 12: apply accessibility settings to the static gates read by every
            // tween/particle call site, rather than threading a flag through each of them.
            Tetriblox.Presentation.Animations.UIAnimation.ReducedMotion = saveService.CurrentSaveData.Settings.ReducedMotion;
            ParticleManager.ReducedParticles = saveService.CurrentSaveData.Settings.ReducedParticles;
            GridPresenter.ColorBlindMode = saveService.CurrentSaveData.Settings.ColorBlindMode;
            Tetriblox.Presentation.Theme.UIDesignSystem.HighContrastMode = saveService.CurrentSaveData.Settings.HighContrastMode;

            // ─────────────────────────── STAGE: AUDIO ────────────────────────
            // (no distinct eager audio-system init exists today beyond the IAudioService
            // registration above - AudioManager resolves its dependency lazily per scene)

            // Initialize achievements listener immediately to hook Events
            _container.Resolve<AchievementsManager>();
            _container.Resolve<Tetriblox.Puzzle.Missions.AchievementManager>();
            _container.Resolve<Tetriblox.Puzzle.Missions.MissionManager>();
            _container.Resolve<Tetriblox.Puzzle.Challenges.DailyChallengeManager>();
            _container.Resolve<Tetriblox.Puzzle.Challenges.WeeklyChallengeManager>();
            _container.Resolve<Tetriblox.Puzzle.Statistics.PlayerStatisticsTracker>();
            _container.Resolve<Tetriblox.Puzzle.Economy.WelcomeBackService>().CheckWelcomeBack();

            // Sprint 13 Phase 1: eager-resolve the services that self-initialize by reading local
            // JSON at construction time (remote config values, live event schedule).
            _container.Resolve<IRemoteConfigService>();
            _container.Resolve<ILiveEventService>();

            // Sprint 13 Part 10: session-length analytics bookend - start now, end in OnApplicationQuit.
            _analyticsService = _container.Resolve<IAnalyticsService>();
            _sessionStartRealtime = Time.realtimeSinceStartup;
            _analyticsService.LogEvent("session_start");

            // ──────────────────── STAGE: GAMEPLAY (state machine) ────────────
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

            _container.RegisterInstance<IGameStateMachine>(_stateMachine);
            _container.RegisterInstance<GameStateMachine>((GameStateMachine)_stateMachine);

            // Transition to Initial State
            _stateMachine.TransitionTo<BootState>();
        }

        private void Start()
        {
            // Execute bootloader scenes sequence
            ExecuteStartupSequence();
        }

        private void OnApplicationQuit()
        {
            float sessionSeconds = Time.realtimeSinceStartup - _sessionStartRealtime;
            _analyticsService?.LogEvent("session_end", new System.Collections.Generic.Dictionary<string, object> { { "session_seconds", sessionSeconds } });
        }

        private void ExecuteStartupSequence()
        {
            _stateMachine?.TransitionTo<SplashState>();
            // Sprint 15: consistent fade transition instead of a raw scene cut, matching every
            // other menu-to-menu transition in the app.
            SceneTransition.LoadScene("Splash");
        }

        /// <summary>
        /// Retrieves the DIContainer containing all resolved services.
        /// </summary>
        public DIContainer Container => _container;
    }
}
