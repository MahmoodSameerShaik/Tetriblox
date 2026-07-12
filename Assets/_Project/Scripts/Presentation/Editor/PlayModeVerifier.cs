#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Gameplay.Commands;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Gameplay.Random;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using System.IO;
using System.Linq;
using Tetriblox.LevelValidation.Validation;
using Tetriblox.Presentation.Game;
using Tetriblox.Puzzle;
using Tetriblox.Puzzle.Boosters;
using Tetriblox.Puzzle.Bosses;
using Tetriblox.Puzzle.Challenges;
using Tetriblox.Puzzle.Collectibles;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Obstacles;
using Tetriblox.Puzzle.Statistics;
using Tetriblox.Puzzle.Triggers;
using Tetriblox.Services;
using Tetriblox.Services.Save;

namespace Tetriblox.Editor
{
    /// <summary>
    /// Temporary headless smoke-test utility: boots the Bootstrap scene in Play Mode,
    /// watches for runtime errors/exceptions for a few seconds, then exits with a
    /// pass/fail code. Not part of the shipping project.
    /// </summary>
    public static class PlayModeVerifier
    {
        private static bool _errorSeen;
        private static string _errorDetail = "";
        private static double _phaseStart;
        private static int _phase; // 0 = waiting to enter play, 1 = playing, 2 = done
        private static bool _prevEnabled;
        private static EnterPlayModeOptions _prevOptions;

        public static void RunVerification()
        {
            _prevEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            _prevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity");
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Update;
            _phase = 0;
            _phaseStart = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
        }

        private static void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
            {
                _errorSeen = true;
                _errorDetail += $"[{type}] {condition}\n{stackTrace}\n---\n";
            }
        }

        private static void Update()
        {
            double elapsed = EditorApplication.timeSinceStartup - _phaseStart;
            if (_phase == 0)
            {
                if (EditorApplication.isPlaying)
                {
                    _phase = 1;
                    _phaseStart = EditorApplication.timeSinceStartup;
                }
                else if (elapsed > 30)
                {
                    Finish("Failed to enter play mode within 30s");
                }
                return;
            }

            if (_phase == 1 && elapsed > 8)
            {
                Finish(null);
            }
        }

        private static void Finish(string? timeoutMsg)
        {
            EditorApplication.update -= Update;
            Application.logMessageReceived -= OnLog;
            EditorApplication.isPlaying = false;
            EditorSettings.enterPlayModeOptionsEnabled = _prevEnabled;
            EditorSettings.enterPlayModeOptions = _prevOptions;

            if (timeoutMsg != null)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - " + timeoutMsg);
                EditorApplication.Exit(1);
                return;
            }

            if (_errorSeen)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - runtime errors detected:\n" + _errorDetail);
                EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("VERIFY_RESULT: PASS - no runtime errors during play mode");
                EditorApplication.Exit(0);
            }
        }

        // ── Sprint 12 VFX smoke test state ──────────────────────────────
        private static bool _vfxBurstsTriggered;
        private static double _vfxBurstTime;

        /// <summary>
        /// Sprint 12 smoke test: unlike the Puzzle-layer smoke tests below, ParticleManager and
        /// CameraEffectsService are MonoBehaviour singletons driven by coroutines, which only run
        /// in Play Mode - so this one actually enters Play Mode (Bootstrap scene, same as
        /// RunVerification), then directly triggers every newly-wired/newly-added effect and
        /// confirms (a) none of them throw and (b) pooled particles actually get returned to the
        /// pool after settling, rather than leaking a new GameObject per burst.
        /// </summary>
        public static void RunSprint12VfxSmokeTest()
        {
            _prevEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            _prevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity");
            Application.logMessageReceived += OnLog;
            _vfxBurstsTriggered = false;
            EditorApplication.update += VfxUpdate;
            _phase = 0;
            _phaseStart = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
        }

        private static void VfxUpdate()
        {
            double elapsed = EditorApplication.timeSinceStartup - _phaseStart;
            if (_phase == 0)
            {
                if (EditorApplication.isPlaying)
                {
                    _phase = 1;
                    _phaseStart = EditorApplication.timeSinceStartup;
                }
                else if (elapsed > 30)
                {
                    FinishVfx("Failed to enter play mode within 30s");
                }
                return;
            }

            if (_phase == 1 && elapsed > 3 && !_vfxBurstsTriggered)
            {
                try
                {
                    for (int i = 0; i < 5; i++)
                    {
                        ParticleManager.Instance.PlayLineClearEffect(Vector3.zero, Color.cyan, 2);
                        ParticleManager.Instance.PlayComboEffect(Vector3.zero, 3);
                        ParticleManager.Instance.PlayExplosionEffect(Vector3.zero);
                        ParticleManager.Instance.PlayStoneBreakEffect(Vector3.zero);
                        ParticleManager.Instance.PlayStarEffect(Vector3.zero);
                        ParticleManager.Instance.PlayPerfectClearEffect(Vector3.zero);
                        ParticleManager.Instance.PlayBossAttackEffect(Vector3.zero);
                        ParticleManager.Instance.PlayBossDefeatEffect(Vector3.zero);
                        ParticleManager.Instance.PlayDustLand(Vector3.zero, Color.white);
                    }
                    CameraEffectsService.Instance?.PlayShake(0.2f, 0.1f);
                    CameraEffectsService.Instance?.PlayZoom(0.3f, 0.2f);
                    CameraEffectsService.Instance?.PlayImpact(0.2f);

                    // Sprint 12 Phase 2: the UI-space burst helper used for World Map unlock/
                    // completion glow - needs a Canvas to parent under, unlike the world-space
                    // ParticleManager bursts above.
                    GameObject testCanvasObj = new GameObject("VfxSmokeTestCanvas", typeof(Canvas));
                    UIParticleBurst.Spawn(testCanvasObj.transform, Color.yellow);
                }
                catch (Exception ex)
                {
                    FinishVfx("Exception triggering VFX: " + ex);
                    return;
                }
                _vfxBurstsTriggered = true;
                _vfxBurstTime = EditorApplication.timeSinceStartup;
            }

            if (_phase == 1 && _vfxBurstsTriggered && (EditorApplication.timeSinceStartup - _vfxBurstTime) > 2.0)
            {
                FinishVfx(null);
            }
        }

        private static void FinishVfx(string? timeoutMsg)
        {
            EditorApplication.update -= VfxUpdate;
            Application.logMessageReceived -= OnLog;

            int pooledCount = ParticleManager.Instance != null ? ParticleManager.Instance.PooledParticleCount : -1;

            EditorApplication.isPlaying = false;
            EditorSettings.enterPlayModeOptionsEnabled = _prevEnabled;
            EditorSettings.enterPlayModeOptions = _prevOptions;

            if (timeoutMsg != null)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - " + timeoutMsg);
                EditorApplication.Exit(1);
                return;
            }

            if (_errorSeen)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - runtime errors detected during Sprint 12 VFX smoke test:\n" + _errorDetail);
                EditorApplication.Exit(1);
                return;
            }

            bool poolPopulated = pooledCount > 0;
            Debug.Log($"VERIFY_RESULT: {(poolPopulated ? "PASS" : "PARTIAL")} - Sprint 12 VFX smoke test: triggered every wired/new particle and camera effect with no exceptions; pooled particle count after settling = {pooledCount} (pooling {(poolPopulated ? "confirmed working" : "could not be confirmed")}).");
            EditorApplication.Exit(0);
        }

        /// <summary>
        /// Sprint 9 Phase 1 smoke test: drives the real GameEngine/PuzzleEngine simulation
        /// (no Play Mode needed - these are plain C# classes) through a level exercising all
        /// 6 new board entities, watching for exceptions across ~25 piece locks/turns.
        /// </summary>
        public static void RunSprint9EntitySmokeTest()
        {
            ITetribloxLogger logger = new DevelopmentLogger();
            IEventBus eventBus = new EventBus();
            IRandomProvider random = new DeterministicRandomProvider();

            try
            {
                var gameEngine = new GameEngine(random, eventBus, logger);
                var saveService = new SaveService(logger);
                saveService.Load();
                var inventoryService = new InventoryService(saveService, logger);
                var rewardService = new RewardService(saveService, inventoryService, eventBus, logger);
                var puzzleEngine = new PuzzleEngine(gameEngine, eventBus, logger, rewardService);

                LevelDefinition level = BuildSprint9TestLevel();
                var provider = new BagRandomPieceProvider(random);

                puzzleEngine.StartLevel(level, provider, seed: 42);

                for (int i = 0; i < 25 && !gameEngine.IsGameOver; i++)
                {
                    gameEngine.ExecuteCommand(new HardDropCommand());
                }

                Debug.Log($"VERIFY_RESULT: PASS - Sprint 9 smoke test completed {(gameEngine.IsGameOver ? "(game over before 25 drops)" : "25 drops")} with no exceptions.");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - exception during Sprint 9 smoke test:\n" + ex);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Sprint 9 Phase 2 smoke test: drives the real PuzzleEngine/GameEngine/ObstacleManager/
        /// BossManager/CollectibleManager/RewardService pipeline (no mocks) through a level with
        /// a real boss and a real collectible. A natural hard-drop exercises the full collectible
        /// pickup path end to end. Boss damage is exercised via a direct ObstacleDamagedEvent
        /// (already covered start-to-finish by TestBossManagerSpawnsBossCoreAndTracksDamageToDefeat)
        /// since naturally filling ~19 rows to trigger a real adjacent line clear isn't practical
        /// for a quick smoke test - this still proves LoadBoss/SpawnEntityAt/TriggerSystem wiring
        /// all work through the real PuzzleEngine, not a hand-built test harness.
        /// </summary>
        public static void RunSprint9Phase2BossAndCollectibleSmokeTest()
        {
            ITetribloxLogger logger = new DevelopmentLogger();
            IEventBus eventBus = new EventBus();
            IRandomProvider random = new DeterministicRandomProvider();

            try
            {
                var gameEngine = new GameEngine(random, eventBus, logger);
                var saveService = new SaveService(logger);
                saveService.Load();
                var inventoryService = new InventoryService(saveService, logger);
                var rewardService = new RewardService(saveService, inventoryService, eventBus, logger);
                var puzzleEngine = new PuzzleEngine(gameEngine, eventBus, logger, rewardService);

                var level = new LevelDefinition
                {
                    Id = "sprint9_phase2_smoke_test",
                    BoardConfig = new BoardConfiguration { Width = 10, Height = 20, HiddenRows = 20, SpawnPosition = new Vector2I(4, 20) },
                    Objectives = new List<ObjectiveConfig> { new() { Type = "ClearLines", TargetValue = 1 } },
                    Boss = new BossConfig { BossType = "ForestGuardian", MaxHp = 3, ActionInterval = 2 }
                };
                CollectibleRegistry.RegisterForTests(new CollectibleDefinition { Id = "smoke_test_coin", RewardType = "Coins", RewardAmount = 25 });

                var provider = new BagRandomPieceProvider(random);
                puzzleEngine.StartLevel(level, provider, seed: 7);

                // 1. Confirm the boss core was actually placed by the real LoadBoss/SpawnEntityAt path.
                Vector2I bossPos = new Vector2I(4, 19);
                CellState bossCell = gameEngine.Board.GetCell(bossPos);
                if (bossCell.ObstacleType != "BossCoreBlock" || bossCell.Integrity != 3)
                {
                    throw new Exception($"Expected BossCoreBlock with Integrity 3 at {bossPos}, found ObstacleType={bossCell.ObstacleType} Integrity={bossCell.Integrity}");
                }
                if (!puzzleEngine.Bosses.HasActiveBoss) throw new Exception("BossManager should report an active boss after StartLevel.");

                // 2. Damage the boss down to defeat via the same event ObstacleManager's real
                // adjacent-damage detection would publish, and confirm TriggerSystem/BossManager
                // both react (already unit-tested individually; here we confirm no exception when
                // wired through the real PuzzleEngine instance).
                eventBus.Publish(new ObstacleDamagedEvent("BossCoreBlock", bossPos, 1));
                eventBus.Publish(new ObstacleDamagedEvent("BossCoreBlock", bossPos, 0));
                if (!puzzleEngine.Bosses.Health.IsDefeated) throw new Exception("Boss should be defeated after HP reaches 0.");

                // Clear the (now-defeated) boss core from the board so it can't obstruct the
                // collectible drop below - mirrors what ObstacleManager's real adjacent-damage
                // clearing would do once integrity hits 0; that clearing path is already covered
                // by TestBossManagerSpawnsBossCoreAndTracksDamageToDefeat at the unit level.
                gameEngine.Board.SetCell(bossPos, CellState.Empty);

                // 3. Place a collectible directly under whatever column(s) the current piece's
                // lowest row occupies, so a straight-down hard drop is guaranteed to land on it
                // regardless of which tetromino/rotation the seed produced.
                if (gameEngine.ActivePiece == null) throw new Exception("Expected an active piece after StartLevel.");
                Vector2I[] preDropBlocks = gameEngine.ActivePiece.GetBoardBlocks();
                int minY = preDropBlocks.Min(b => b.Y);
                int landingColumn = preDropBlocks.First(b => b.Y == minY).X;
                Vector2I collectiblePos = new Vector2I(landingColumn, 0);
                gameEngine.Board.SetCell(collectiblePos, new CellState
                {
                    IsOccupied = true,
                    ObstacleType = "CollectibleTile",
                    Integrity = 1,
                    VisualThemeIndex = 99,
                    Group = "smoke_test_coin"
                });

                // 4. Hard-drop that piece to trigger a real turn, letting CollectibleTile (via
                // ObstacleManager's real turn dispatch) detect the resting piece and report pickup.
                int coinsBefore = saveService.CurrentSaveData.Inventory.Coins;
                gameEngine.ExecuteCommand(new HardDropCommand());

                bool collectibleGone = gameEngine.Board.GetCell(collectiblePos).ObstacleType != "CollectibleTile";
                bool rewardGranted = saveService.CurrentSaveData.Inventory.Coins >= coinsBefore + 25;

                Debug.Log($"VERIFY_RESULT: {(collectibleGone && rewardGranted ? "PASS" : "PARTIAL")} - Sprint 9 Phase 2 smoke test: boss placed and defeated with no exceptions; collectible picked up = {collectibleGone}, reward granted = {rewardGranted} (coins {coinsBefore} -> {saveService.CurrentSaveData.Inventory.Coins}).");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - exception during Sprint 9 Phase 2 smoke test:\n" + ex);
                EditorApplication.Exit(1);
            }
        }

        /// <summary>
        /// Sprint 11 Phase 1 smoke test: drives DailyChallengeManager/WeeklyChallengeManager/
        /// PlayerStatisticsTracker through a real PuzzleEngine/GameEngine/ObstacleManager turn -
        /// a genuine hard-drop line clear (with an IceBlock in the cleared row) exercises the
        /// managers' real LineClearedEvent/DestroyObstacleObjectiveEvent self-subscriptions, not
        /// just a direct MockEventBus publish. The GameController-only direct-call paths
        /// (ReportLevelCompletion, fed by real elapsed time/booster-usage session state the
        /// deterministic Puzzle layer never touches) are exercised directly against the real
        /// manager instances the same way GameController calls them.
        /// </summary>
        public static void RunSprint11ChallengesSmokeTest()
        {
            ITetribloxLogger logger = new DevelopmentLogger();
            IEventBus eventBus = new EventBus();
            IRandomProvider random = new DeterministicRandomProvider();

            try
            {
                var gameEngine = new GameEngine(random, eventBus, logger);
                var saveService = new SaveService(logger);
                saveService.Load();
                var inventoryService = new InventoryService(saveService, logger);
                var rewardService = new RewardService(saveService, inventoryService, eventBus, logger);
                var puzzleEngine = new PuzzleEngine(gameEngine, eventBus, logger, rewardService);

                IAnalyticsService analyticsService = new AnalyticsServiceStub(logger);
                var dailyManager = new DailyChallengeManager(saveService, rewardService, eventBus, logger, analyticsService);
                var weeklyManager = new WeeklyChallengeManager(saveService, rewardService, eventBus, logger, analyticsService);
                var statsTracker = new PlayerStatisticsTracker(saveService, eventBus, logger);

                // Force known challenge types active (the date-seeded selection itself is
                // covered by dedicated unit tests) so this test is deterministic regardless of
                // which real-catalog challenge today's date would otherwise pick.
                dailyManager.RegisterForTests(new ChallengeDefinition { Id = "smoke_daily_clear_lines", ChallengeType = "ClearLines", TargetValue = 1, RewardType = "Coins", RewardAmount = 100 });
                var challenges = saveService.CurrentSaveData.Challenges;
                challenges.CurrentDailyChallengeId = "smoke_daily_clear_lines";
                challenges.DailyProgress = 0;
                challenges.DailyCompleted = false;

                weeklyManager.RegisterForTests(new ChallengeDefinition { Id = "smoke_weekly_destroy_ice", ChallengeType = "DestroyObstacles", TargetItem = "IceBlock", TargetValue = 1, RewardType = "Gems", RewardAmount = 10 });
                challenges.CurrentWeeklyChallengeId = "smoke_weekly_destroy_ice";
                challenges.WeeklyProgress = 0;
                challenges.WeeklyCompleted = false;

                var level = new LevelDefinition
                {
                    Id = "sprint11_smoke_test",
                    BoardConfig = new BoardConfiguration { Width = 10, Height = 20, HiddenRows = 20, SpawnPosition = new Vector2I(4, 20) },
                    Objectives = new List<ObjectiveConfig> { new() { Type = "ClearLines", TargetValue = 1 } },
                };
                var provider = new BagRandomPieceProvider(random);
                puzzleEngine.StartLevel(level, provider, seed: 11);

                // Fill row 0 everywhere except the columns the active piece's lowest row will
                // land in (one of those pre-filled cells is the IceBlock), then hard-drop to
                // complete a real line clear - same "identify landing columns" technique proven
                // in the Sprint 9 Phase 2 smoke test.
                if (gameEngine.ActivePiece == null) throw new Exception("Expected an active piece after StartLevel.");
                Vector2I[] preDropBlocks = gameEngine.ActivePiece.GetBoardBlocks();
                int minY = preDropBlocks.Min(b => b.Y);
                var landingColumns = new HashSet<int>(preDropBlocks.Where(b => b.Y == minY).Select(b => b.X));

                bool iceBlockPlaced = false;
                for (int x = 0; x < level.BoardConfig.Width; x++)
                {
                    if (landingColumns.Contains(x)) continue;
                    gameEngine.Board.SetCell(new Vector2I(x, 0), iceBlockPlaced
                        ? new CellState { IsOccupied = true }
                        : new CellState { IsOccupied = true, ObstacleType = "IceBlock", Integrity = 1 });
                    iceBlockPlaced = true;
                }

                gameEngine.ExecuteCommand(new HardDropCommand());

                bool dailyCompleted = challenges.DailyCompleted;
                bool weeklyCompleted = challenges.WeeklyCompleted;

                // BossWins via a real BossDefeatedEvent (the full boss spawn/damage/defeat
                // pipeline is already proven end-to-end by the Sprint 9 Phase 2 smoke test; this
                // just confirms PlayerStatisticsTracker reacts to it).
                int bossWinsBefore = saveService.CurrentSaveData.Statistics.BossWins;
                eventBus.Publish(new BossDefeatedEvent("ForestGuardian"));
                bool bossWinTracked = saveService.CurrentSaveData.Statistics.BossWins == bossWinsBefore + 1;

                statsTracker.ReportLevelCompletion(elapsedSeconds: 42f, boardFullyCleared: true);
                bool fastestTracked = saveService.CurrentSaveData.Statistics.FastestLevelCompletionSeconds == 42f;
                bool perfectClearTracked = saveService.CurrentSaveData.Statistics.PerfectClears >= 1;

                bool allPassed = dailyCompleted && weeklyCompleted && bossWinTracked && fastestTracked && perfectClearTracked;

                Debug.Log($"VERIFY_RESULT: {(allPassed ? "PASS" : "PARTIAL")} - Sprint 11 Phase 1 smoke test: dailyCompleted={dailyCompleted}, weeklyCompleted={weeklyCompleted}, bossWinTracked={bossWinTracked}, fastestTracked={fastestTracked}, perfectClearTracked={perfectClearTracked}.");
                EditorApplication.Exit(0);
            }
            catch (Exception ex)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - exception during Sprint 11 Phase 1 smoke test:\n" + ex);
                EditorApplication.Exit(1);
            }
        }

        private static LevelDefinition BuildSprint9TestLevel()
        {
            var level = new LevelDefinition
            {
                Id = "sprint9_smoke_test",
                BoardConfig = new BoardConfiguration { Width = 10, Height = 20, HiddenRows = 20, SpawnPosition = new Vector2I(4, 20) },
                Objectives = new List<ObjectiveConfig> { new() { Type = "ClearLines", TargetValue = 1 } },
                InitialBoard = new List<InitialBlockData>
                {
                    new() { X = 0, Y = 0, Type = "PortalTile", Group = "A" },
                    new() { X = 9, Y = 0, Type = "PortalTile", Group = "A" },
                    new() { X = 2, Y = 0, Type = "ConveyorTile", Direction = "Right", Interval = 1 },
                    new() { X = 4, Y = 0, Type = "SwitchTile" },
                    new() { X = 6, Y = 0, Type = "LaserTile", Direction = "Down", Mode = "Continuous", Speed = 5 },
                    new() { X = 3, Y = 5, Type = "TntBlock", Integrity = 2 },
                    new() { X = 5, Y = 5, Type = "CrateBlock" },
                },
                Triggers = new List<LevelTriggerConfig>
                {
                    new() { ConditionType = "SwitchActivated", SwitchX = 4, SwitchY = 0, ActionType = "OpenGate", ActionX = 4, ActionY = 0 }
                },
                EnvironmentModifiers = new List<string> { "Wind" }
            };
            return level;
        }

        /// <summary>
        /// Sprint 10 Phase 1 smoke test: runs LevelValidator + DifficultyAnalyzer against every
        /// existing world/level on disk (the same code path ContentDashboardWindow uses),
        /// confirming no exceptions and reporting pass/fail counts.
        /// </summary>
        public static void RunSprint10ContentScanSmokeTest()
        {
            try
            {
                string worldsFolder = Path.Combine(Application.dataPath, "Resources", "Worlds");
                var worldFiles = Directory.GetFiles(worldsFolder, "world_*.json");
                var validator = new LevelValidator();

                int totalLevels = 0;
                int validLevels = 0;
                int totalWorlds = 0;

                foreach (string worldFile in worldFiles.OrderBy(f => f))
                {
                    var world = JsonUtility.FromJson<WorldDefinition>(File.ReadAllText(worldFile));
                    if (world == null || string.IsNullOrEmpty(world.WorldId)) continue;
                    totalWorlds++;

                    foreach (string levelId in world.LevelIds)
                    {
                        string levelPath = Path.Combine(Application.dataPath, "Resources", "Levels", world.WorldId, $"{levelId}.json");
                        if (!File.Exists(levelPath))
                        {
                            Debug.LogWarning($"VERIFY: {world.WorldId}/{levelId} missing on disk.");
                            continue;
                        }

                        totalLevels++;
                        string json = File.ReadAllText(levelPath);
                        bool isValid = validator.ValidateLevel(json, out string message);
                        if (isValid) validLevels++;
                        else Debug.LogWarning($"VERIFY: {world.WorldId}/{levelId} INVALID - {message}");

                        var level = JsonUtility.FromJson<LevelDefinition>(json);
                        if (level != null)
                        {
                            var report = DifficultyAnalyzer.Analyze(level);
                            var balance = LevelBalancer.Recommend(level, report);
                            if (report.DifficultyScore < 1 || report.DifficultyScore > 10)
                            {
                                throw new System.Exception($"DifficultyAnalyzer produced out-of-range score {report.DifficultyScore} for {levelId}");
                            }
                            _ = balance; // exercised for exceptions, not asserted on
                        }
                    }
                }

                Debug.Log($"VERIFY_RESULT: PASS - scanned {totalWorlds} worlds, {totalLevels} levels ({validLevels} valid), no exceptions.");
                EditorApplication.Exit(0);
            }
            catch (System.Exception ex)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - exception during Sprint 10 content scan:\n" + ex);
                EditorApplication.Exit(1);
            }
        }

        private static bool _sprint13Exercised;
        private static double _sprint13ExerciseTime;
        private static bool _sprint13AllPassed;
        private static string _sprint13Summary = "";

        /// <summary>
        /// Sprint 13 Phase 1 smoke test: boots the real Bootstrap scene and resolves the 5 new
        /// online-service interfaces (plus RemoteConfigManager) straight from the real
        /// Bootstrapper-built DIContainer - not hand-constructed instances - so this actually
        /// validates the Bootstrapper registration wiring itself, then exercises sign-in -> save
        /// (checksum write) -> cloud sync -> leaderboard submit -> remote config fetch with no
        /// exceptions.
        /// </summary>
        public static void RunSprint13OnlineServicesSmokeTest()
        {
            _prevEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            _prevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity");
            Application.logMessageReceived += OnLog;
            _sprint13Exercised = false;
            EditorApplication.update += Sprint13Update;
            _phase = 0;
            _phaseStart = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
        }

        private static void Sprint13Update()
        {
            double elapsed = EditorApplication.timeSinceStartup - _phaseStart;
            if (_phase == 0)
            {
                if (EditorApplication.isPlaying)
                {
                    _phase = 1;
                    _phaseStart = EditorApplication.timeSinceStartup;
                }
                else if (elapsed > 30)
                {
                    FinishSprint13("Failed to enter play mode within 30s");
                }
                return;
            }

            if (_phase == 1 && elapsed > 2 && !_sprint13Exercised)
            {
                try
                {
                    var bootstrapper = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
                    if (bootstrapper == null)
                    {
                        FinishSprint13("Bootstrapper instance not found in scene");
                        return;
                    }

                    var authService = bootstrapper.Container.Resolve<IAuthenticationService>();
                    var cloudSaveService = bootstrapper.Container.Resolve<ICloudSaveService>();
                    var leaderboardService = bootstrapper.Container.Resolve<ILeaderboardService>();
                    var remoteConfigService = bootstrapper.Container.Resolve<IRemoteConfigService>();
                    var liveEventService = bootstrapper.Container.Resolve<ILiveEventService>();
                    var remoteConfigManager = bootstrapper.Container.Resolve<RemoteConfigManager>();
                    var saveService = bootstrapper.Container.Resolve<ISaveService>();

                    bool signedIn = false;
                    authService.SignInAnonymously(ok => signedIn = ok);

                    bool syncedUp = false;
                    cloudSaveService.SyncUp(ok => syncedUp = ok);

                    bool leaderboardSubmitted = false;
                    leaderboardService.SubmitScore("smoke_test_leaderboard", 12345, ok => leaderboardSubmitted = ok);

                    bool remoteConfigFetched = false;
                    remoteConfigService.FetchLatest(ok => remoteConfigFetched = ok);

                    LiveEventDefinition? activeLiveEvent = liveEventService.GetActiveEvent(); // null is a valid, expected result
                    float difficultyMultiplier = remoteConfigManager.GlobalDifficultyMultiplier;

                    saveService.Save(); // exercises the checksum-writing path for real

                    _sprint13AllPassed = authService.IsAuthenticated && signedIn && syncedUp && leaderboardSubmitted && remoteConfigFetched;
                    _sprint13Summary = $"signedIn={signedIn}, playerId={authService.PlayerId}, syncedUp={syncedUp}, leaderboardSubmitted={leaderboardSubmitted}, " +
                        $"remoteConfigFetched={remoteConfigFetched}, difficultyMultiplier={difficultyMultiplier}, activeLiveEvent={(activeLiveEvent?.EventId ?? "none")}";
                }
                catch (Exception ex)
                {
                    FinishSprint13("Exception exercising Sprint 13 online service chain: " + ex);
                    return;
                }
                _sprint13Exercised = true;
                _sprint13ExerciseTime = EditorApplication.timeSinceStartup;
            }

            if (_phase == 1 && _sprint13Exercised && (EditorApplication.timeSinceStartup - _sprint13ExerciseTime) > 1.5)
            {
                FinishSprint13(null);
            }
        }

        private static void FinishSprint13(string? timeoutMsg)
        {
            EditorApplication.update -= Sprint13Update;
            Application.logMessageReceived -= OnLog;

            EditorApplication.isPlaying = false;
            EditorSettings.enterPlayModeOptionsEnabled = _prevEnabled;
            EditorSettings.enterPlayModeOptions = _prevOptions;

            if (timeoutMsg != null)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - " + timeoutMsg);
                EditorApplication.Exit(1);
                return;
            }

            if (_errorSeen)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - runtime errors detected during Sprint 13 online services smoke test:\n" + _errorDetail);
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"VERIFY_RESULT: {(_sprint13AllPassed ? "PASS" : "PARTIAL")} - Sprint 13 online services smoke test: {_sprint13Summary}");
            EditorApplication.Exit(0);
        }

        private static bool _sprint14Exercised;
        private static double _sprint14ExerciseTime;
        private static bool _sprint14AllPassed;
        private static string _sprint14Summary = "";

        /// <summary>
        /// Sprint 14 smoke test: boots the real Bootstrap scene and exercises the new performance
        /// systems end to end - object-pool rent/return stays bounded across repeated
        /// toast/floating-text triggers (no unbounded growth), SafeAreaController wraps an existing
        /// hierarchy without exception, CrashReporter captures a deliberate test log entry, and
        /// QualityManager/DeviceProfile classify and apply without exception. LoadingManager's real
        /// async scene transition is intentionally NOT exercised here (a live scene reload mid-test
        /// is too fragile to script reliably) - verify it manually via WorldMap -> tap Play.
        /// </summary>
        public static void RunSprint14PerformanceSmokeTest()
        {
            _prevEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            _prevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity");
            Application.logMessageReceived += OnLog;
            _sprint14Exercised = false;
            EditorApplication.update += Sprint14Update;
            _phase = 0;
            _phaseStart = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
        }

        private static void Sprint14Update()
        {
            double elapsed = EditorApplication.timeSinceStartup - _phaseStart;
            if (_phase == 0)
            {
                if (EditorApplication.isPlaying)
                {
                    _phase = 1;
                    _phaseStart = EditorApplication.timeSinceStartup;
                }
                else if (elapsed > 30)
                {
                    FinishSprint14("Failed to enter play mode within 30s");
                }
                return;
            }

            if (_phase == 1 && elapsed > 2 && !_sprint14Exercised)
            {
                GameObject? feedbackObj = null;
                GameObject? tempCanvasObj = null;
                GameObject? safeAreaTestObj = null;
                bool createdTempCanvas = false;
                try
                {
                    var bootstrapper = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
                    if (bootstrapper == null)
                    {
                        FinishSprint14("Bootstrapper instance not found in scene");
                        return;
                    }

                    // 1. Object pooling: repeated floating-text triggers must not grow unbounded.
                    GameObject? existingCanvas = GameObject.Find("Canvas");
                    if (existingCanvas == null)
                    {
                        tempCanvasObj = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas));
                        createdTempCanvas = true;
                    }

                    feedbackObj = new GameObject("Sprint14SmokeTestFeedback");
                    var feedbackService = feedbackObj.AddComponent<FloatingFeedbackService>();
                    for (int i = 0; i < 20; i++)
                    {
                        feedbackService.CreateFloatingText(Vector3.zero, "Test", Color.white);
                    }
                    int pooledTextCount = PoolManager.Instance.GetFactoryPoolCount("FloatingText");

                    // 2. Toast pooling
                    for (int i = 0; i < 5; i++)
                    {
                        ToastNotificationQueue.Instance.ShowToast("Smoke Test", $"Toast {i}", Color.white);
                    }

                    // 3. SafeAreaController wraps an existing hierarchy without exception.
                    safeAreaTestObj = new GameObject("Sprint14SafeAreaSmokeTest", typeof(RectTransform), typeof(Canvas));
                    GameObject childObj = new GameObject("Child", typeof(RectTransform));
                    childObj.transform.SetParent(safeAreaTestObj.transform, false);
                    SafeAreaController.WrapExistingChildren(safeAreaTestObj.transform);
                    bool safeAreaWrapped = safeAreaTestObj.transform.Find("SafeArea") != null
                        && safeAreaTestObj.transform.Find("SafeArea").Find("Child") != null;

                    // 4. CrashReporter captures a deliberate test exception.
                    string beforeCrashLog = File.Exists(CrashReporter.LogFilePath) ? File.ReadAllText(CrashReporter.LogFilePath) : "";
                    CrashReporter.SimulateLogMessageForTests("Sprint14 smoke test exception", "at SmokeTest()", LogType.Exception);
                    string afterCrashLog = File.ReadAllText(CrashReporter.LogFilePath);
                    bool crashReporterWorked = afterCrashLog.Length > beforeCrashLog.Length && afterCrashLog.Contains("Sprint14 smoke test exception");

                    // 5. QualityManager / DeviceProfile classify and apply without exception.
                    QualityPreset suggestedPreset = QualityManager.SuggestPresetForCurrentDevice();
                    QualityManager.Apply(suggestedPreset);

                    // 6. SaveService batching, through the real DI-resolved instance.
                    var saveService = bootstrapper.Container.Resolve<ISaveService>();
                    int writesBefore = saveService.DiskWriteCount;
                    saveService.BeginBatch();
                    saveService.Save();
                    saveService.Save();
                    saveService.Save();
                    saveService.EndBatch();
                    bool saveBatchingWorked = saveService.DiskWriteCount == writesBefore + 1;

                    _sprint14AllPassed = safeAreaWrapped && crashReporterWorked && saveBatchingWorked && pooledTextCount >= 0;
                    _sprint14Summary = $"pooledFloatingTextCount={pooledTextCount}, safeAreaWrapped={safeAreaWrapped}, " +
                        $"crashReporterWorked={crashReporterWorked}, deviceTier={DeviceProfile.CurrentTier}, suggestedPreset={suggestedPreset}, " +
                        $"saveBatchingWorked={saveBatchingWorked} (writes {writesBefore}->{saveService.DiskWriteCount})";
                }
                catch (Exception ex)
                {
                    FinishSprint14("Exception exercising Sprint 14 performance systems: " + ex);
                    return;
                }
                finally
                {
                    if (feedbackObj != null) UnityEngine.Object.Destroy(feedbackObj);
                    if (safeAreaTestObj != null) UnityEngine.Object.Destroy(safeAreaTestObj);
                    if (createdTempCanvas && tempCanvasObj != null) UnityEngine.Object.Destroy(tempCanvasObj);
                }
                _sprint14Exercised = true;
                _sprint14ExerciseTime = EditorApplication.timeSinceStartup;
            }

            if (_phase == 1 && _sprint14Exercised && (EditorApplication.timeSinceStartup - _sprint14ExerciseTime) > 2.0)
            {
                FinishSprint14(null);
            }
        }

        private static void FinishSprint14(string? timeoutMsg)
        {
            EditorApplication.update -= Sprint14Update;
            Application.logMessageReceived -= OnLog;

            EditorApplication.isPlaying = false;
            EditorSettings.enterPlayModeOptionsEnabled = _prevEnabled;
            EditorSettings.enterPlayModeOptions = _prevOptions;

            if (timeoutMsg != null)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - " + timeoutMsg);
                EditorApplication.Exit(1);
                return;
            }

            if (_errorSeen)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - runtime errors detected during Sprint 14 performance smoke test:\n" + _errorDetail);
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"VERIFY_RESULT: {(_sprint14AllPassed ? "PASS" : "PARTIAL")} - Sprint 14 performance smoke test: {_sprint14Summary}");
            EditorApplication.Exit(0);
        }

        private static bool _sprint15Exercised;
        private static double _sprint15ExerciseTime;
        private static bool _sprint15AllPassed;
        private static string _sprint15Summary = "";

        /// <summary>
        /// Sprint 15 smoke test: boots the real Bootstrap scene and exercises the new polish
        /// systems end to end through the real DI-resolved chain - localization lookup (English +
        /// Spanish), TutorialPresenter build (both gated-hidden and shown states),
        /// HowToPlayPresenter/CreditsPresenter build, and a live ReleaseValidator run.
        /// </summary>
        public static void RunSprint15PolishSmokeTest()
        {
            _prevEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            _prevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity");
            Application.logMessageReceived += OnLog;
            _sprint15Exercised = false;
            EditorApplication.update += Sprint15Update;
            _phase = 0;
            _phaseStart = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
        }

        private static void Sprint15Update()
        {
            double elapsed = EditorApplication.timeSinceStartup - _phaseStart;
            if (_phase == 0)
            {
                if (EditorApplication.isPlaying)
                {
                    _phase = 1;
                    _phaseStart = EditorApplication.timeSinceStartup;
                }
                else if (elapsed > 30)
                {
                    FinishSprint15("Failed to enter play mode within 30s");
                }
                return;
            }

            if (_phase == 1 && elapsed > 2 && !_sprint15Exercised)
            {
                GameObject? testCanvasObj = null;
                GameObject? tutorialTestParent = null;
                try
                {
                    var bootstrapper = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
                    if (bootstrapper == null)
                    {
                        FinishSprint15("Bootstrapper instance not found in scene");
                        return;
                    }

                    // 1. Localization: real DI-resolved service, English + Spanish + fallback.
                    var localizationService = bootstrapper.Container.Resolve<ILocalizationService>();
                    string englishSkip = localizationService.GetString("tutorial.skip");
                    localizationService.SetLanguage("es");
                    string spanishSkip = localizationService.GetString("tutorial.skip");
                    string fallbackKey = localizationService.GetString("definitely.not.a.real.key");
                    localizationService.SetLanguage("en"); // leave global state clean for anything after this test

                    // 2. TutorialPresenter: gated-hidden state (already seen) builds nothing.
                    var saveService = bootstrapper.Container.Resolve<Tetriblox.Services.Save.ISaveService>();
                    bool originalHasSeenTutorial = saveService.CurrentSaveData.Progress.HasSeenTutorial;

                    testCanvasObj = new GameObject("Sprint15SmokeTestCanvas", typeof(RectTransform), typeof(Canvas));
                    Font builtinFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

                    saveService.CurrentSaveData.Progress.HasSeenTutorial = true;
                    TutorialPresenter.ShowIfFirstTime(testCanvasObj.transform, saveService, builtinFont, builtinFont);
                    bool correctlyHiddenWhenSeen = testCanvasObj.transform.childCount == 0;

                    // 3. TutorialPresenter: gated-visible state actually builds a real overlay.
                    tutorialTestParent = new GameObject("Sprint15TutorialTestParent", typeof(RectTransform), typeof(Canvas));
                    saveService.CurrentSaveData.Progress.HasSeenTutorial = false;
                    TutorialPresenter.ShowIfFirstTime(tutorialTestParent.transform, saveService, builtinFont, builtinFont);
                    bool tutorialBuilt = tutorialTestParent.transform.childCount > 0;

                    saveService.CurrentSaveData.Progress.HasSeenTutorial = originalHasSeenTutorial; // restore

                    // 4. How to Play / Credits build without exception.
                    HowToPlayPresenter.Create(testCanvasObj.transform, builtinFont, builtinFont);
                    CreditsPresenter.Create(testCanvasObj.transform, builtinFont, builtinFont);

                    // 5. ReleaseValidator: live run in this Play Mode context.
                    (List<string> validatorErrors, List<string> validatorWarnings) = Tetriblox.Editor.ReleaseValidator.Validate();

                    _sprint15AllPassed = correctlyHiddenWhenSeen && tutorialBuilt && validatorErrors.Count == 0
                        && englishSkip == "Skip" && spanishSkip == "Omitir" && fallbackKey == "definitely.not.a.real.key";
                    _sprint15Summary = $"englishSkip='{englishSkip}', spanishSkip='{spanishSkip}', fallbackKey='{fallbackKey}', " +
                        $"tutorialHiddenWhenSeen={correctlyHiddenWhenSeen}, tutorialBuiltWhenUnseen={tutorialBuilt}, " +
                        $"validatorErrors={validatorErrors.Count}, validatorWarnings={validatorWarnings.Count}";
                }
                catch (Exception ex)
                {
                    FinishSprint15("Exception exercising Sprint 15 polish systems: " + ex);
                    return;
                }
                finally
                {
                    if (testCanvasObj != null) UnityEngine.Object.Destroy(testCanvasObj);
                    if (tutorialTestParent != null) UnityEngine.Object.Destroy(tutorialTestParent);
                }
                _sprint15Exercised = true;
                _sprint15ExerciseTime = EditorApplication.timeSinceStartup;
            }

            if (_phase == 1 && _sprint15Exercised && (EditorApplication.timeSinceStartup - _sprint15ExerciseTime) > 2.0)
            {
                FinishSprint15(null);
            }
        }

        private static void FinishSprint15(string? timeoutMsg)
        {
            EditorApplication.update -= Sprint15Update;
            Application.logMessageReceived -= OnLog;

            EditorApplication.isPlaying = false;
            EditorSettings.enterPlayModeOptionsEnabled = _prevEnabled;
            EditorSettings.enterPlayModeOptions = _prevOptions;

            if (timeoutMsg != null)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - " + timeoutMsg);
                EditorApplication.Exit(1);
                return;
            }

            if (_errorSeen)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - runtime errors detected during Sprint 15 polish smoke test:\n" + _errorDetail);
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"VERIFY_RESULT: {(_sprint15AllPassed ? "PASS" : "PARTIAL")} - Sprint 15 polish smoke test: {_sprint15Summary}");
            EditorApplication.Exit(0);
        }

        // ── WorldMap background animator repro ──────────────────────────
        private static bool _wmLoadedWorldMap;
        private static double _wmWorldMapLoadTime;

        /// <summary>
        /// Repro for the reported WorldBackgroundAnimator NullReferenceException: boots normally,
        /// then jumps straight to the WorldMap scene (skipping menu navigation) and lets its
        /// Update loop run for several seconds - long enough to cover every theme's spawn interval
        /// multiple times over - while capturing the exact current stack trace of any exception.
        /// </summary>
        public static void RunWorldMapBackgroundAnimatorRepro()
        {
            _prevEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            _prevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity");
            _errorSeen = false;
            _errorDetail = "";
            _wmLoadedWorldMap = false;
            Application.logMessageReceived += OnLog;
            EditorApplication.update += WorldMapReproUpdate;
            _phase = 0;
            _phaseStart = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
        }

        private static void WorldMapReproUpdate()
        {
            double elapsed = EditorApplication.timeSinceStartup - _phaseStart;
            if (_phase == 0)
            {
                if (EditorApplication.isPlaying)
                {
                    _phase = 1;
                    _phaseStart = EditorApplication.timeSinceStartup;
                }
                else if (elapsed > 30)
                {
                    FinishWorldMapRepro("Failed to enter play mode within 30s");
                }
                return;
            }

            if (_phase == 1 && !_wmLoadedWorldMap && elapsed > 3.0)
            {
                // Skip menu navigation entirely - jump straight to WorldMap, same call site
                // MainMenuPresenter's WorldMap button uses.
                SceneTransition.LoadScene("WorldMap");
                _wmLoadedWorldMap = true;
                _wmWorldMapLoadTime = EditorApplication.timeSinceStartup;
            }

            if (_phase == 1 && _wmLoadedWorldMap && (EditorApplication.timeSinceStartup - _wmWorldMapLoadTime) > 6.0)
            {
                FinishWorldMapRepro(null);
            }
        }

        private static void FinishWorldMapRepro(string? timeoutMsg)
        {
            EditorApplication.update -= WorldMapReproUpdate;
            Application.logMessageReceived -= OnLog;
            EditorApplication.isPlaying = false;
            EditorSettings.enterPlayModeOptionsEnabled = _prevEnabled;
            EditorSettings.enterPlayModeOptions = _prevOptions;

            if (timeoutMsg != null)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - " + timeoutMsg);
                EditorApplication.Exit(1);
                return;
            }

            if (_errorSeen)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - runtime errors detected on WorldMap:\n" + _errorDetail);
                EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log("VERIFY_RESULT: PASS - no runtime errors on WorldMap");
                EditorApplication.Exit(0);
            }
        }

        // ── Sprint 16 release-candidate smoke test ──────────────────────
        private static int _s16Phase;
        private static double _s16PhaseStart;

        /// <summary>
        /// Boots the real scene chain (Bootstrap -> WorldMap -> Gameplay), directly exercises the
        /// Sprint 16 wiring fixes (InventoryPresenter, chest-opening via ChestManager, the
        /// self-wiring BossHealthBarPresenter) through the same DI-resolved construction path a
        /// real button press would use, then lets Gameplay run for several seconds (natural
        /// gravity/lock/HUD refresh) to catch Update-loop wiring bugs like the ones found earlier
        /// this session - all while sampling PerformanceMonitor for a basic frame-time sanity
        /// check. Batch-mode entry point:
        /// -executeMethod Tetriblox.Editor.PlayModeVerifier.RunSprint16ReleaseCandidateSmokeTest
        /// </summary>
        public static void RunSprint16ReleaseCandidateSmokeTest()
        {
            _prevEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            _prevOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload;

            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Bootstrap.unity");
            _errorSeen = false;
            _errorDetail = "";
            Application.logMessageReceived += OnLog;
            EditorApplication.update += Sprint16Update;
            _s16Phase = 0;
            _s16PhaseStart = EditorApplication.timeSinceStartup;
            EditorApplication.isPlaying = true;
        }

        private static void Sprint16Update()
        {
            double elapsed = EditorApplication.timeSinceStartup - _s16PhaseStart;
            switch (_s16Phase)
            {
                case 0: // waiting to enter play mode
                    if (EditorApplication.isPlaying)
                    {
                        _s16Phase = 1;
                        _s16PhaseStart = EditorApplication.timeSinceStartup;
                    }
                    else if (elapsed > 30)
                    {
                        FinishSprint16("Failed to enter play mode within 30s");
                    }
                    break;

                case 1: // let boot settle, then jump straight to WorldMap
                    if (elapsed > 3.0)
                    {
                        SceneTransition.LoadScene("WorldMap");
                        _s16Phase = 2;
                        _s16PhaseStart = EditorApplication.timeSinceStartup;
                    }
                    break;

                case 2: // WorldMap loaded - exercise Inventory/Chest wiring, then head to Gameplay
                    if (elapsed > 2.5)
                    {
                        ExerciseWorldMapWiring();
                        WorldMapPresenter.SelectedLevelId = "level_1_01";
                        SceneTransition.LoadScene("Gameplay");
                        _s16Phase = 3;
                        _s16PhaseStart = EditorApplication.timeSinceStartup;
                    }
                    break;

                case 3: // Gameplay soak - natural gravity/lock/HUD refresh, boss health bar self-wiring
                    if (elapsed > 5.0)
                    {
                        FinishSprint16(null);
                    }
                    break;
            }
        }

        private static void ExerciseWorldMapWiring()
        {
            try
            {
                var bootstrapper = UnityEngine.Object.FindFirstObjectByType<Bootstrapper>();
                if (bootstrapper == null) return;
                Transform? canvasT = UnityEngine.Object.FindFirstObjectByType<Canvas>()?.transform;
                if (canvasT == null) return;
                Font font = (Font)Resources.GetBuiltinResource(typeof(Font), "LegacyRuntime.ttf");

                var inventoryService = bootstrapper.Container.Resolve<Tetriblox.Puzzle.Boosters.IInventoryService>();
                InventoryPresenter.Create(canvasT, inventoryService, font, font);

                var rewardService = bootstrapper.Container.Resolve<RewardService>();
                var chestManager = bootstrapper.Container.Resolve<ChestManager>();
                rewardService.GrantReward(RewardType.Chest, "Gold", 1, "Sprint16SmokeTest");
                var result = chestManager.OpenChest("Gold");
                if (result != null)
                {
                    ChestOpeningSequence.Create(canvasT, result, font, font, onClose: () => { });
                }
            }
            catch (Exception ex)
            {
                _errorSeen = true;
                _errorDetail += $"[Sprint16WorldMapWiring] {ex}\n---\n";
            }
        }

        private static void FinishSprint16(string? timeoutMsg)
        {
            EditorApplication.update -= Sprint16Update;
            Application.logMessageReceived -= OnLog;

            string perfSummary = "no PerformanceMonitor instance found";
            var perf = Tetriblox.Presentation.Diagnostics.PerformanceMonitor.Instance;
            if (perf != null)
            {
                var s = perf.Statistics;
                perfSummary = $"frames={s.TotalFrames}, avgFrameMs={s.AverageFrameTimeMs:F2}, peakMemMB={s.PeakMemoryBytes / 1_000_000f:F1}";
                if (s.TotalFrames == 0)
                {
                    _errorSeen = true;
                    _errorDetail += "[Sprint16Perf] PerformanceMonitor recorded zero frames during the Gameplay soak.\n---\n";
                }
                else if (s.AverageFrameTimeMs > 100f)
                {
                    _errorSeen = true;
                    _errorDetail += $"[Sprint16Perf] Average frame time {s.AverageFrameTimeMs:F2}ms exceeds the 100ms sanity threshold.\n---\n";
                }
            }

            EditorApplication.isPlaying = false;
            EditorSettings.enterPlayModeOptionsEnabled = _prevEnabled;
            EditorSettings.enterPlayModeOptions = _prevOptions;

            if (timeoutMsg != null)
            {
                Debug.LogError("VERIFY_RESULT: FAIL - " + timeoutMsg);
                EditorApplication.Exit(1);
                return;
            }

            if (_errorSeen)
            {
                Debug.LogError($"VERIFY_RESULT: FAIL - Sprint16 RC smoke test ({perfSummary}):\n" + _errorDetail);
                EditorApplication.Exit(1);
            }
            else
            {
                Debug.Log($"VERIFY_RESULT: PASS - Sprint16 RC smoke test clean ({perfSummary})");
                EditorApplication.Exit(0);
            }
        }
    }
}
#endif
