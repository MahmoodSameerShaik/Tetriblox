using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Infrastructure.State;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Commands;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Puzzle;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Objectives;
using Tetriblox.Services.Save;
using Tetriblox.Puzzle.Boosters;
using Tetriblox.Presentation.Theme;
using Tetriblox.Presentation.Animations;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// Coordinates puzzle gameplay logic, reads JSON level configs, manages HUD and UI Canvas updates,
    /// and handles win/loss screen states.
    /// </summary>
    public class GameController : MonoBehaviour
    {
        private ISaveService? _saveService;
        private IGameStateMachine? _stateMachine;
        private Tetriblox.Infrastructure.Logging.ITetribloxLogger? _logger;
        private IEventBus? _eventBus;
        private Tetriblox.Gameplay.ReplayRecorder? _replayRecorder;
        private WorldLoader? _worldLoader;

        private Tetriblox.Puzzle.Economy.RewardService? _rewardService;
        private Tetriblox.Puzzle.Missions.MissionManager? _missionManager;
        private Tetriblox.Puzzle.Economy.BoosterShopManager? _boosterShopManager;
        private Tetriblox.Puzzle.Challenges.DailyChallengeManager? _dailyChallengeManager;
        private Tetriblox.Puzzle.Challenges.WeeklyChallengeManager? _weeklyChallengeManager;
        private Tetriblox.Puzzle.Statistics.PlayerStatisticsTracker? _statisticsTracker;
        private Tetriblox.Services.IAnalyticsService? _analyticsService;
        private Tetriblox.Services.ILocalizationService? _localizationService;
        private Tetriblox.Services.IPurchaseService? _purchaseService;
        private Tetriblox.Services.IAdsService? _adsService;
        private Tetriblox.Services.RemoteConfigManager? _remoteConfigManager;
        private Tetriblox.Services.LocalLiveEventService? _liveEventService;

        private GameEngine? _engine;
        private PuzzleEngine? _puzzle;

        private LevelDefinition? _currentLevel;
        private bool _isRunning;
        private long _currentTick;

        // Statistics
        private int _score;
        private int _lines;
        private int _level;
        private int _placementsCount;
        private float _elapsedTimeSeconds;
        private int _undoCount;
        private int _hintCount;

        // States
        private bool _isPaused;

        /// <summary>Read-only pause state, exposed for other components on the same GameObject
        /// (e.g. WorldBackgroundAnimator) to gate their own per-frame work without duplicating pause logic.</summary>
        public bool IsPaused => _isPaused;

        private bool _isGameOver;
        private bool _isVictory;
        private string _gameOverReason = "";
        private int _victoryStars;

        // Cheat states
        private bool _isAdminPanelOpen;

        // Hint solver results
        private bool _hasHint;
        private int _hintBestX;
        private int _hintBestRot;

        // Canvas UI References
        private GameObject? _canvasObj;
        private Text? _scoreText;
        private Text? _linesText;
        private Text? _levelText;
        private Text? _timeText;
        private Text? _timeLabelText;
        private Text? _boosterStatsText;
        private Text? _hintOverlayText;
        private Text? _goalsStatusText;
        private Text? _pauseGoalsText;

        // Sprint 14: dirty-tracking so UpdateUIState() only touches Text.text (and rebuilds the
        // objectives string) when the underlying value actually changed, instead of unconditionally
        // every frame - avoids Unity's internal text-layout-dirty cost and per-frame string churn
        // with no change to what gets displayed or when.
        private string _lastUiScoreText = "";
        private string _lastUiLinesText = "";
        private string _lastUiLevelText = "";
        private string _lastUiBoosterStatsText = "";
        private string _lastUiTimeText = "";
        private string _lastUiHintText = "";
        private string _lastUiObjectivesText = "";
        private readonly List<(string type, int current, bool completed)> _lastObjectiveSnapshot = new();
        private Text? _undoBtnText;
        private Text? _hintBtnText;
        private Text? _hudCurrencyText;

        // Sprint 6 Booster Framework Fields
        private BoosterManager? _boosterManager;
        private IInventoryService? _inventoryService;
        private readonly Dictionary<string, (Button Button, Text Text, Image Image, Image Icon)> _boosterButtons = new();
        private bool _isTimerFrozen;
        private float _freezeRemainingTime;
        private int _comboStreak;

        private class ControllerHistoryState
        {
            public int Score;
            public int Lines;
            public int Level;
            public int PlacementsCount;
            public float ElapsedTimeSeconds;
            public int ComboStreak;
            public List<int> ObjectiveProgress = new();
        }
        private readonly Stack<ControllerHistoryState> _controllerHistory = new();

        // Overlay gameobjects for state switching
        private GameObject? _pauseOverlayObj;
        private GameObject? _victoryOverlayObj;
        private GameObject? _failureOverlayObj;
        private GameObject? _adminPanelObj;

        private void Start()
        {
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper == null)
            {
                // Raw Debug.LogError is intentional here: ITetribloxLogger itself comes from
                // bootstrapper's container, so there's nothing to route through yet.
                Debug.LogError("[GAME_CONTROLLER] Bootstrapper instance not found!");
                return;
            }

            _saveService = bootstrapper.Container.Resolve<ISaveService>();
            _stateMachine = bootstrapper.Container.Resolve<IGameStateMachine>();
            _logger = bootstrapper.Container.Resolve<Tetriblox.Infrastructure.Logging.ITetribloxLogger>();
            _eventBus = bootstrapper.Container.Resolve<IEventBus>();
            _replayRecorder = bootstrapper.Container.Resolve<Tetriblox.Gameplay.ReplayRecorder>();
            _worldLoader = bootstrapper.Container.Resolve<WorldLoader>();

            _inventoryService = bootstrapper.Container.Resolve<IInventoryService>();
            _boosterManager = bootstrapper.Container.Resolve<BoosterManager>();
            _rewardService = bootstrapper.Container.Resolve<Tetriblox.Puzzle.Economy.RewardService>();
            _missionManager = bootstrapper.Container.Resolve<Tetriblox.Puzzle.Missions.MissionManager>();
            _boosterShopManager = bootstrapper.Container.Resolve<Tetriblox.Puzzle.Economy.BoosterShopManager>();
            _dailyChallengeManager = bootstrapper.Container.Resolve<Tetriblox.Puzzle.Challenges.DailyChallengeManager>();
            _weeklyChallengeManager = bootstrapper.Container.Resolve<Tetriblox.Puzzle.Challenges.WeeklyChallengeManager>();
            _statisticsTracker = bootstrapper.Container.Resolve<Tetriblox.Puzzle.Statistics.PlayerStatisticsTracker>();
            _analyticsService = bootstrapper.Container.Resolve<Tetriblox.Services.IAnalyticsService>();
            _localizationService = bootstrapper.Container.Resolve<Tetriblox.Services.ILocalizationService>();
            _purchaseService = bootstrapper.Container.Resolve<Tetriblox.Services.IPurchaseService>();
            _adsService = bootstrapper.Container.Resolve<Tetriblox.Services.IAdsService>();
            _remoteConfigManager = bootstrapper.Container.Resolve<Tetriblox.Services.RemoteConfigManager>();
            _liveEventService = bootstrapper.Container.Resolve<Tetriblox.Services.ILiveEventService>() as Tetriblox.Services.LocalLiveEventService;

            _engine = bootstrapper.Container.Resolve<GameEngine>();
            _puzzle = bootstrapper.Container.Resolve<PuzzleEngine>();

            _engine.OnTickIncremented += OnTickIncrementedHandler;

            _eventBus.Subscribe<LineClearedEvent>(OnLineCleared);
            _eventBus.Subscribe<PieceLockedEvent>(OnPieceLocked);
            _eventBus.Subscribe<VictoryEvent>(OnVictoryEvent);
            _eventBus.Subscribe<FailureEvent>(OnFailureEvent);

            // Booster Event Registrations
            _eventBus.Subscribe<ExecuteBoosterActionEvent>(OnExecuteBoosterAction);
            _eventBus.Subscribe<ExecuteTargetedBoosterEvent>(OnExecuteTargetedBooster);
            _eventBus.Subscribe<TargetModeEvent>(OnTargetModeChanged);
            _eventBus.Subscribe<SaveHistoryEvent>(OnSaveHistory);

            LoadSelectedLevel();
            CreateUI();

            // Sprint 15: shown once, ever - gated by PlayerProgress.HasSeenTutorial.
            if (_saveService != null && _canvasObj != null)
            {
                Font tutorialTitleFont = GetBestFont("Fonts/Outfit-Bold", "LegacyRuntime.ttf");
                Font tutorialBodyFont = GetBestFont("Fonts/Outfit-Regular", "LegacyRuntime.ttf");
                TutorialPresenter.ShowIfFirstTime(_canvasObj.transform, _saveService, tutorialTitleFont, tutorialBodyFont);
            }
        }

        private void OnTickIncrementedHandler(long tick)
        {
            _currentTick = tick;
        }

        private void Update()
        {
            Align3DPresenters();

            // Toggle Pause State
            if (UnityEngine.Input.GetKeyDown(KeyCode.Escape) || UnityEngine.Input.GetKeyDown(KeyCode.P))
            {
                if (IsTargetModeActive)
                {
                    _boosterManager?.CancelActive();
                }
                else if (!_isGameOver && !_isVictory)
                {
                    TogglePause();
                }
            }

            // Developer cheat hotkeys (Admin panel shortcuts) - never active in release builds.
            if (Debug.isDebugBuild)
            {
                HandleAdminCheats();
            }

            if (_isRunning && !_isPaused && !_isGameOver && !_isVictory)
            {
                _elapsedTimeSeconds += Time.deltaTime;
                _engine?.Update(Time.deltaTime);
            }

            UpdateUIState();
        }

        private void LoadSelectedLevel()
        {
            if (_engine == null || _puzzle == null || _logger == null || _saveService == null) return;

            string selectedId = WorldMapPresenter.SelectedLevelId;
            
            string worldId = "world_1";
            var world = _worldLoader?.FindWorldForLevel(selectedId);
            if (world != null)
            {
                worldId = world.WorldId;
            }

            TextAsset levelAsset = Resources.Load<TextAsset>($"Levels/{worldId}/{selectedId}");
            if (levelAsset == null)
            {
                _logger.Log(LogSeverity.Error, $"Level config {selectedId} not found in Resources/Levels/{worldId}/.", "CONTROLLER");
                ReturnToWorldMap();
                return;
            }

            int worldIdx = 1;
            if (worldId.StartsWith("world_") && int.TryParse(worldId.Substring(6), out int parsedWorldIdx))
            {
                worldIdx = parsedWorldIdx;
            }
            var activeTheme = WorldThemeRegistry.GetTheme(worldIdx);
            var animator = gameObject.GetComponent<WorldBackgroundAnimator>();
            if (animator == null) animator = gameObject.AddComponent<WorldBackgroundAnimator>();
            if (activeTheme != null) animator.ChangeTheme(activeTheme.NodeStyle);

            LevelLoader loader = new LevelLoader(_logger);
            _currentLevel = loader.LoadLevel(levelAsset.text);

            if (_currentLevel == null)
            {
                _logger.Log(LogSeverity.Error, $"Failed to parse level config JSON for {selectedId}", "CONTROLLER");
                ReturnToWorldMap();
                return;
            }

            _score = 0;
            _lines = 0;
            _level = 1;
            _placementsCount = 0;
            _elapsedTimeSeconds = 0f;
            _undoCount = 0;
            _hintCount = 0;
            _isPaused = false;
            _isGameOver = false;
            _isVictory = false;
            _hasHint = false;

            _analyticsService?.LogEvent("level_attempt_started", new Dictionary<string, object> { { "level_id", selectedId } });

            // Sanitize old boss stage obstacle coordinates if present so row 0 is never blocked
            if (_currentLevel.InitialBoard != null)
            {
                foreach (var b in _currentLevel.InitialBoard)
                {
                    if (b.Y == 0 && b.Type == "SteelBlock") b.Y = 5;
                }
            }

            IPieceProvider provider;
            if (_currentLevel.PieceSequence != null && _currentLevel.PieceSequence.Count > 0 && _currentLevel.PieceSequence.Count != 17)
            {
                var list = _puzzle.Objectives.CreateObjectiveInstance_ConvertPieceList(_currentLevel.PieceSequence, _engine.RandomProvider);
                provider = list;
            }
            else
            {
                if (_currentLevel.AllowedPieceTypes != null && _currentLevel.AllowedPieceTypes.Count > 0)
                {
                    List<TetrominoType> allowedList = new List<TetrominoType>();
                    foreach (var typeStr in _currentLevel.AllowedPieceTypes)
                    {
                        if (Enum.TryParse<TetrominoType>(typeStr, true, out var pieceType))
                        {
                            allowedList.Add(pieceType);
                        }
                    }
                    provider = new BagRandomPieceProvider(_engine.RandomProvider, allowedList);
                }
                else
                {
                    provider = new BagRandomPieceProvider(_engine.RandomProvider);
                }
            }

            int dynamicSeed = Environment.TickCount ^ Guid.NewGuid().GetHashCode();
            _replayRecorder?.StartRecording(_currentLevel.Id, dynamicSeed);

            if (_saveService?.CurrentSaveData?.Progress != null)
            {
                var progress = _saveService.CurrentSaveData.Progress;
                var record = progress.CompletedLevels.Find(r => r.LevelId == _currentLevel.Id);
                if (record == null)
                {
                    record = new LevelCompletionRecord { LevelId = _currentLevel.Id };
                    progress.CompletedLevels.Add(record);
                }
                record.AttemptsCount++;
                _saveService.Save();
            }

            _puzzle.StartLevel(_currentLevel, provider, dynamicSeed);
            UpdateGravitySpeed();
            _isRunning = true;
        }

        public void DispatchCommand(IGameplayCommand command)
        {
            if (!_isRunning || _engine == null || _isPaused || _isGameOver || _isVictory) return;
            _hasHint = false;
            _replayRecorder?.RecordCommand(command.GetType().Name);
            _engine.ExecuteCommand(command);
        }

        private void OnLineCleared(LineClearedEvent evt)
        {
            int linesCleared = evt.RowIndices.Count;
            _lines += linesCleared;

            // Score evaluation
            int baseScore = linesCleared switch
            {
                1 => 100,
                2 => 300,
                3 => 500,
                4 => 800,
                _ => 0
            };
            _score += baseScore * _level;
            _eventBus?.Publish(new ScoreChangedEvent(_score));

            // Level progression speed scaling
            if (_lines >= _level * 10)
            {
                _level++;
                UpdateGravitySpeed();
            }
        }

        private void UpdateGravitySpeed()
        {
            if (_engine == null) return;
            // Base speed is 0.70s per drop at level 1 (comfortable speed), speeds up by 0.05s per level, capped at 0.12s
            float interval = Mathf.Max(0.12f, 0.70f - (_level - 1) * 0.05f);
            _engine.Configure(interval, 0.5f, 15);
        }

        private void OnPieceLocked(PieceLockedEvent evt)
        {
            _placementsCount++;

            if (_currentLevel != null && _currentLevel.PlacementLimit > 0 && _placementsCount >= _currentLevel.PlacementLimit)
            {
                StartCoroutine(CheckEndConditionsAfterPlacement());
            }
        }

        private System.Collections.IEnumerator CheckEndConditionsAfterPlacement()
        {
            yield return null; // Wait 1 frame for objective progress to evaluate
            if (_puzzle != null && !_puzzle.Objectives.AreAllObjectivesCompleted() && _isRunning)
            {
                bool hasStones = false;
                if (_engine != null)
                {
                    int w = _engine.Board.Configuration.Width;
                    int h = _engine.Board.Configuration.Height;
                    for (int x = 0; x < w; x++)
                    {
                        for (int y = 0; y < h; y++)
                        {
                            if (_engine.Board.GetCell(new Vector2I(x, y)).ObstacleType == "StoneBlock")
                            {
                                hasStones = true;
                                break;
                            }
                        }
                        if (hasStones) break;
                    }
                }
                string reason = hasStones ? "Stone Remaining" : "No Moves Left";
                _puzzle.Failure.HandleFailure(reason);
            }
        }

        private void OnVictoryEvent(VictoryEvent evt)
        {
            _isVictory = true;
            _isRunning = false;

            CameraEffectsService.Instance?.PlayZoom(0.8f, 0.6f);

            if (_stateMachine != null)
            {
                _stateMachine.TransitionTo<VictoryState>();
            }

            _victoryStars = StarEvaluator.Evaluate(
                _currentLevel!,
                _score,
                _placementsCount,
                _elapsedTimeSeconds,
                _undoCount,
                _hintCount
            );

            if (_saveService != null)
            {
                // A single level win triggers several independent Save() calls below (reward
                // grants, mission progress, challenge progress, stats tracker, plus the explicit
                // Save() at the end) - batch them into one real disk write instead of 8-10.
                _saveService.BeginBatch();

                _replayRecorder?.StopRecording();
                if (_currentLevel != null)
                {
                    string replayPath = System.IO.Path.Combine(Application.persistentDataPath, $"replay_{_currentLevel.Id}.json");
                    _replayRecorder?.SaveToFile(replayPath);
                }

                var saveData = _saveService.CurrentSaveData;
                string levelId = WorldMapPresenter.SelectedLevelId;

                int levelNum = 1;
                // Parse actual level number from format level_X_YY or level_XX
                string[] parts = levelId.Split('_');
                if (parts.Length >= 2 && int.TryParse(parts[parts.Length - 1], out int num))
                {
                    levelNum = num;
                    // For multiple worlds, compute global level num:
                    // e.g. world 2 start level is 26
                    var wDef = _worldLoader?.FindWorldForLevel(levelId);
                    if (wDef != null && wDef.WorldId.StartsWith("world_") && int.TryParse(wDef.WorldId.Substring(6), out int wIdx))
                    {
                        levelNum = (wIdx - 1) * 25 + num;
                    }
                }
                else if (levelId.StartsWith("level") && int.TryParse(levelId.Substring(5), out int legacyNum))
                {
                    levelNum = legacyNum;
                }

                var record = saveData.Progress.CompletedLevels.Find(r => r.LevelId == levelId);
                if (record == null)
                {
                    record = new LevelCompletionRecord { LevelId = levelId };
                    saveData.Progress.CompletedLevels.Add(record);
                }

                if (_victoryStars > record.StarsEarned)
                {
                    record.StarsEarned = _victoryStars;
                }
                record.Completed = true;
                if (_score > record.HighScore)
                {
                    record.HighScore = _score;
                }

                // Update Difficulty Analytics
                record.WinsCount++;
                record.TotalCompletionTime += _elapsedTimeSeconds;
                record.TotalMovesUsed += _placementsCount;
                record.TotalBoostersUsed += (_undoCount + _hintCount);

                int nextLevelNum = levelNum + 1;
                int totalLevelCount = _worldLoader?.GetAllWorlds().Sum(w => w.LevelIds.Count) ?? 125;
                if (nextLevelNum > saveData.Progress.MaxUnlockedLevel && nextLevelNum <= totalLevelCount)
                {
                    saveData.Progress.MaxUnlockedLevel = nextLevelNum;
                }

                // Check World completion and boss unlocks
                var currentWorld = _worldLoader?.FindWorldForLevel(levelId);
                if (currentWorld != null)
                {
                    if (currentWorld.BossLevelId == levelId)
                    {
                        var worldRec = saveData.Progress.CompletedWorlds.Find(w => w.WorldId == currentWorld.WorldId);
                        if (worldRec == null)
                        {
                            worldRec = new WorldCompletionRecord { WorldId = currentWorld.WorldId };
                            saveData.Progress.CompletedWorlds.Add(worldRec);
                        }
                        worldRec.Completed = true;
                        worldRec.BossDefeated = true;

                        // Unlock next world dynamically
                        foreach (var nextWorld in _worldLoader!.GetAllWorlds())
                        {
                            if (nextWorld.UnlockRequirement == currentWorld.WorldId)
                            {
                                if (int.TryParse(nextWorld.WorldId.Substring(6), out int nextWorldIdx))
                                {
                                    if (nextWorldIdx > saveData.Progress.MaxUnlockedWorld)
                                    {
                                        saveData.Progress.MaxUnlockedWorld = nextWorldIdx;
                                    }
                                }
                            }
                        }
                    }
                }

                saveData.Statistics.TotalLevelsWon++;
                saveData.Statistics.TotalLinesCleared += _lines;
                saveData.Statistics.GamesPlayed++;

                // --- Sprint 8: Reward XP + Coins based on stars ---
                bool isPerfectWin = (_undoCount == 0 && _hintCount == 0);
                bool isBossLevel = (currentWorld != null && currentWorld.BossLevelId == levelId);

                int coinReward = isBossLevel ? 500 : (50 * _victoryStars);
                int xpReward   = isBossLevel ? 100 : (20 * _victoryStars);

                if (isPerfectWin)
                {
                    coinReward = (int)(coinReward * 1.25f);
                    saveData.Statistics.PerfectWins++;
                }

                _rewardService?.GrantReward(Tetriblox.Puzzle.Economy.RewardType.Coins, "coins", coinReward, "VictoryLevel");
                _rewardService?.GrantReward(Tetriblox.Puzzle.Economy.RewardType.XP, "xp", xpReward, "VictoryLevel");

                // Chest drops
                if (isBossLevel)
                {
                    _rewardService?.GrantReward(Tetriblox.Puzzle.Economy.RewardType.Chest, "Gold", 1, "BossVictory");
                }
                else
                {
                    float roll = UnityEngine.Random.value;
                    if (roll < 0.02f)      _rewardService?.GrantReward(Tetriblox.Puzzle.Economy.RewardType.Chest, "Gold",   1, "VictoryDrop");
                    else if (roll < 0.12f) _rewardService?.GrantReward(Tetriblox.Puzzle.Economy.RewardType.Chest, "Silver", 1, "VictoryDrop");
                }

                // --- Sprint 8: Update daily mission counters ---
                _missionManager?.UpdateMissionProgress("PlayLevels", 1);
                _missionManager?.UpdateMissionProgress("ClearLines", _lines);
                if (isPerfectWin)
                    _missionManager?.UpdateMissionProgress("PerfectWin", 1);

                // --- Sprint 11: Daily/weekly challenge progress + expanded statistics.
                // Routed through direct calls (not VictoryEvent fields) because elapsed real
                // time and booster-usage-this-session are Presentation-layer session state that
                // the deterministic Puzzle-layer simulation never touches. ---
                _dailyChallengeManager?.ReportLevelCompletion(levelId, _score, _elapsedTimeSeconds, isPerfectWin);
                _weeklyChallengeManager?.ReportLevelCompletion(_victoryStars);
                _statisticsTracker?.ReportLevelCompletion(_elapsedTimeSeconds, IsBoardFullyCleared());

                saveData.Statistics.TotalStars += _victoryStars;

                _saveService.Save();
                _saveService.EndBatch();

                _analyticsService?.LogEvent("level_complete", new Dictionary<string, object>
                {
                    { "level_id", levelId },
                    { "stars", _victoryStars },
                    { "score", _score },
                    { "elapsed_seconds", _elapsedTimeSeconds },
                    { "perfect_win", isPerfectWin }
                });
            }
        }

        /// <summary>True if every visible-height cell is empty - used for the PerfectClears statistic.</summary>
        private bool IsBoardFullyCleared()
        {
            return _engine != null && _engine.Board.IsFullyEmpty();
        }

        // Sprint 15: retry tips shown on the Failure overlay. Selected deterministically by level
        // id (not UnityEngine.Random) so retrying the same level shows a consistent tip rather
        // than a jarring re-roll every attempt. Keys resolve through ILocalizationService; the
        // English fallback text (used if the service isn't resolved) mirrors en.json exactly.
        private static readonly (string Key, string EnglishFallback)[] RetryTips =
        {
            ("failure.tip.hold", "Tip: Use Hold to save a tricky piece for later instead of forcing a bad placement."),
            ("failure.tip.undo", "Tip: Undo is free early on - don't be afraid to use it to recover from a mistake."),
            ("failure.tip.combo", "Tip: Clearing multiple lines at once builds combo bonuses - plan ahead when you can."),
            ("failure.tip.queue", "Tip: Watch the Next Queue so an awkward piece never catches you off guard."),
            ("failure.tip.stack", "Tip: Keep your stack low and even - tall, uneven stacks run out of room fast."),
            ("failure.tip.obstacles", "Tip: Obstacles often need a specific approach - check the objective panel for hints."),
            ("failure.tip.hint", "Tip: The Hint booster can suggest a placement when you're stuck."),
        };

        private string GetRetryTipForLevel(string levelId)
        {
            int index = 0;
            if (!string.IsNullOrEmpty(levelId))
            {
                int hash = 17;
                unchecked
                {
                    foreach (char c in levelId) hash = hash * 31 + c;
                }
                index = Math.Abs(hash) % RetryTips.Length;
            }

            var (key, fallback) = RetryTips[index];
            return _localizationService?.GetString(key) ?? fallback;
        }

        /// <summary>Sprint 15: reveals the 3 victory-star icons one at a time (PopIn, staggered)
        /// instead of all appearing simultaneously. Earned stars are gold, unearned stay dim.</summary>
        private System.Collections.IEnumerator RevealVictoryStars(Transform starsRow)
        {
            for (int i = 0; i < starsRow.childCount; i++)
            {
                Transform starT = starsRow.GetChild(i);
                Text? starTxt = starT.GetComponent<Text>();
                if (starTxt != null)
                {
                    bool earned = i < _victoryStars;
                    starTxt.text = earned ? "★" : "☆";
                    starTxt.color = earned ? UIDesignSystem.TextAccentGoldColor : new Color(0.4f, 0.42f, 0.5f, 0.6f);
                }
                starT.localScale = Vector3.zero;
                UIAnimation.PopIn(starT, 0.3f);
                yield return new WaitForSeconds(0.14f);
            }
        }

        private void OnFailureEvent(FailureEvent evt)
        {
            _isGameOver = true;
            _isRunning = false;
            _gameOverReason = evt.Reason;

            CameraEffectsService.Instance?.PlayShake(0.4f, 0.18f);

            _replayRecorder?.StopRecording();
            if (_currentLevel != null)
            {
                string replayPath = System.IO.Path.Combine(Application.persistentDataPath, $"replay_{_currentLevel.Id}.json");
                _replayRecorder?.SaveToFile(replayPath);
            }

            if (_saveService != null)
            {
                _saveService.BeginBatch();

                var saveData = _saveService.CurrentSaveData;
                string levelId = WorldMapPresenter.SelectedLevelId;
                var record = saveData.Progress.CompletedLevels.Find(r => r.LevelId == levelId);
                if (record == null)
                {
                    record = new LevelCompletionRecord { LevelId = levelId };
                    saveData.Progress.CompletedLevels.Add(record);
                }
                record.FailuresCount++;
                record.TotalCompletionTime += _elapsedTimeSeconds;
                record.TotalMovesUsed += _placementsCount;

                // --- Sprint 8: Stats + mission progress on failure ---
                var fs = _saveService.CurrentSaveData.Statistics;
                fs.GamesPlayed++;
                fs.TotalLosses++;
                _missionManager?.UpdateMissionProgress("PlayLevels", 1);

                _saveService.Save();
                _saveService.EndBatch();

                _analyticsService?.LogEvent("level_failed", new Dictionary<string, object>
                {
                    { "level_id", levelId },
                    { "reason", string.IsNullOrEmpty(_gameOverReason) ? "Unknown" : _gameOverReason },
                    { "elapsed_seconds", _elapsedTimeSeconds }
                });
            }
        }

        private void HandleAdminCheats()
        {
            if (UnityEngine.Input.GetKeyDown(KeyCode.F1))
            {
                _isAdminPanelOpen = !_isAdminPanelOpen;
            }

            if (_isAdminPanelOpen)
            {
                if (UnityEngine.Input.GetKeyDown(KeyCode.U))
                {
                    if (_saveService != null)
                    {
                        var allWorlds = _worldLoader?.GetAllWorlds().ToList() ?? new List<WorldDefinition>();
                        int totalWorlds = allWorlds.Count > 0 ? allWorlds.Count : 5;
                        int totalLevels = allWorlds.Count > 0 ? allWorlds.Sum(w => w.LevelIds.Count) : 125;

                        _saveService.CurrentSaveData.Progress.MaxUnlockedLevel = totalLevels;
                        _saveService.CurrentSaveData.Progress.MaxUnlockedWorld = totalWorlds;
                        _saveService.Save();
                        _logger?.Log(LogSeverity.Info, $"[ADMIN] Unlocked all {totalLevels} levels and all {totalWorlds} worlds.", "ADMIN");
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.J))
                {
                    if (_saveService != null)
                    {
                        var progress = _saveService.CurrentSaveData.Progress;
                        int totalWorlds = _worldLoader?.GetAllWorlds().Count() ?? 5;
                        progress.CurrentWorld = (progress.CurrentWorld % totalWorlds) + 1;
                        _saveService.Save();
                        _logger?.Log(LogSeverity.Info, $"[ADMIN] Jumped to World {progress.CurrentWorld}.", "ADMIN");
                        SceneTransition.LoadScene("WorldMap");
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.L))
                {
                    if (_saveService != null)
                    {
                        var progress = _saveService.CurrentSaveData.Progress;
                        progress.MaxUnlockedLevel = Mathf.Min(progress.MaxUnlockedLevel + 1, 125);
                        _saveService.Save();
                        _logger?.Log(LogSeverity.Info, $"[ADMIN] Level advanced. Max Unlocked: {progress.MaxUnlockedLevel}.", "ADMIN");
                        SceneTransition.LoadScene("WorldMap");
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.V))
                {
                    if (_worldLoader != null && _saveService != null)
                    {
                        int currentW = _saveService.CurrentSaveData.Progress.CurrentWorld;
                        _logger?.Log(LogSeverity.Info, $"[ADMIN] Validating World {currentW}...", "ADMIN");
                        for (int idx = 1; idx <= 25; idx++)
                        {
                            string levelId = $"level_{currentW}_{idx:D2}";
                            TextAsset? asset = Resources.Load<TextAsset>($"Levels/world_{currentW}/{levelId}");
                            if (asset == null)
                            {
                                _logger?.Log(LogSeverity.Error, $"[ADMIN] Level {levelId} MISSING!", "ADMIN");
                            }
                            else
                            {
                                _logger?.Log(LogSeverity.Info, $"[ADMIN] Level {levelId} OK.", "ADMIN");
                            }
                        }
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.K))
                {
                    if (_saveService != null)
                    {
                        _saveService.CurrentSaveData.Inventory.Keys = 10;
                        _saveService.Save();
                        _logger?.Log(LogSeverity.Info, "[ADMIN] Refilled keys to maximum.", "ADMIN");
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.W))
                {
                    _eventBus?.Publish(new VictoryEvent(_score));
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.T))
                {
                    if (_saveService != null)
                    {
                        _saveService.CurrentSaveData.Progress.LastKeyRegenTime = DateTime.UtcNow.AddMinutes(-15).ToString("o");
                        _saveService.UpdateKeyRegeneration();
                        _saveService.Save();
                        _logger?.Log(LogSeverity.Info, "[ADMIN] Timer advanced 15 minutes.", "ADMIN");
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.B))
                {
                    if (_inventoryService != null)
                    {
                        string[] boosterIds = { "Undo", "Hammer", "Bomb", "Shuffle", "Freeze", "Hint" };
                        foreach (var bId in boosterIds)
                        {
                            _inventoryService.AddBooster(bId, 10, "CheatConsole");
                        }
                        _logger?.Log(LogSeverity.Info, "[ADMIN] Refilled all boosters inventory counts to +10 charges.", "ADMIN");
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.I))
                {
                    if (_saveService?.CurrentSaveData?.Inventory?.Boosters != null)
                    {
                        foreach (var bState in _saveService.CurrentSaveData.Inventory.Boosters)
                        {
                            bState.Count = 0;
                        }
                        _saveService.Save();
                        _logger?.Log(LogSeverity.Info, "[ADMIN] Reset all boosters inventory counts to 0 charges.", "ADMIN");
                    }
                }
                // ── Sprint 8 Economy Cheats ──────────────────────────────
                if (UnityEngine.Input.GetKeyDown(KeyCode.C))
                {
                    // C = Grant 10,000 coins
                    _rewardService?.GrantReward(Tetriblox.Puzzle.Economy.RewardType.Coins, "coins", 10000, "CheatConsole");
                    _logger?.Log(LogSeverity.Info, "[ADMIN] Granted 10,000 coins.", "ADMIN");
                    ToastNotificationQueue.Instance.ShowToast("CHEAT ACTIVATED", "+10,000 Coins granted!", new Color(1f, 0.84f, 0f, 1f));
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.G))
                {
                    // G = Grant 50 gems (Diamonds)
                    _rewardService?.GrantReward(Tetriblox.Puzzle.Economy.RewardType.Gems, "gems", 50, "CheatConsole");
                    _logger?.Log(LogSeverity.Info, "[ADMIN] Granted 50 Diamonds.", "ADMIN");
                    ToastNotificationQueue.Instance.ShowToast("CHEAT ACTIVATED", "+50 Diamonds granted!", new Color(0.5f, 0.2f, 1f, 1f));
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.X))
                {
                    // X = Grant 1 Gold + 1 Silver chest
                    _rewardService?.GrantReward(Tetriblox.Puzzle.Economy.RewardType.Chest, "Gold",   1, "CheatConsole");
                    _rewardService?.GrantReward(Tetriblox.Puzzle.Economy.RewardType.Chest, "Silver", 1, "CheatConsole");
                    _saveService?.Save();
                    _logger?.Log(LogSeverity.Info, "[ADMIN] Granted Gold + Silver chest.", "ADMIN");
                    ToastNotificationQueue.Instance.ShowToast("CHEAT ACTIVATED", "Gold + Silver Chest added!", new Color(1f, 0.62f, 0.08f, 1f));
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.S))
                {
                    // S = Reset daily streak
                    if (_saveService != null)
                    {
                        _saveService.CurrentSaveData.Inventory.DailyLoginStreak = 0;
                        _saveService.CurrentSaveData.Inventory.LastDailyClaimDate = string.Empty;
                        _saveService.Save();
                        _logger?.Log(LogSeverity.Info, "[ADMIN] Daily streak reset to 0.", "ADMIN");
                        ToastNotificationQueue.Instance.ShowToast("CHEAT ACTIVATED", "Daily streak reset!", new Color(0.9f, 0.3f, 0.2f, 1f));
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.N))
                {
                    // N = Spawn a test toast notification
                    ToastNotificationQueue.Instance.ShowToast("TEST NOTIFICATION", "Sprint 8 toast system working!", new Color(0.13f, 0.77f, 0.37f, 1f));
                    _logger?.Log(LogSeverity.Info, "[ADMIN] Fired test toast notification.", "ADMIN");
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.P))
                {
                    // P = Grant 500 XP (likely causes level-up)
                    _rewardService?.GrantReward(Tetriblox.Puzzle.Economy.RewardType.XP, "xp", 500, "CheatConsole");
                    _logger?.Log(LogSeverity.Info, "[ADMIN] Granted 500 XP burst.", "ADMIN");
                    ToastNotificationQueue.Instance.ShowToast("CHEAT ACTIVATED", "+500 XP granted!", new Color(0.2f, 0.6f, 1f, 1f));
                }

                // ── Sprint 13 Online Services Admin Tools ──────────────────
                if (UnityEngine.Input.GetKeyDown(KeyCode.A))
                {
                    // A = Fake Purchase (exercises the real duplicate-transaction guard)
                    string txnId = Guid.NewGuid().ToString("N");
                    _purchaseService?.PurchaseProduct("admin_test_product", txnId, success =>
                    {
                        _logger?.Log(LogSeverity.Info, $"[ADMIN] Fake purchase completed: {success}", "ADMIN");
                        ToastNotificationQueue.Instance.ShowToast("CHEAT ACTIVATED", success ? "Fake purchase succeeded!" : "Fake purchase rejected!", new Color(0.2f, 0.8f, 0.9f, 1f));
                    });
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.F))
                {
                    // F = Force Ads (rewarded)
                    _adsService?.ShowRewarded("AdminForced", () =>
                    {
                        _logger?.Log(LogSeverity.Info, "[ADMIN] Forced rewarded ad completed.", "ADMIN");
                        ToastNotificationQueue.Instance.ShowToast("CHEAT ACTIVATED", "Forced rewarded ad shown!", new Color(1f, 0.5f, 0.2f, 1f));
                    });
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.O))
                {
                    // O = Simulate Offline Mode (toggle)
                    Tetriblox.Services.NetworkSimulationState.ForceOffline = !Tetriblox.Services.NetworkSimulationState.ForceOffline;
                    bool offline = Tetriblox.Services.NetworkSimulationState.ForceOffline;
                    _logger?.Log(LogSeverity.Info, $"[ADMIN] Simulate offline mode: {offline}", "ADMIN");
                    ToastNotificationQueue.Instance.ShowToast("CHEAT ACTIVATED", offline ? "Offline mode simulated!" : "Offline simulation disabled.", new Color(0.6f, 0.6f, 0.6f, 1f));
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.Y))
                {
                    // Y = Clear Cloud Save (resets the local sync timestamp/account sync marker)
                    if (_saveService != null)
                    {
                        _saveService.CurrentSaveData.Account.LastSyncTime = string.Empty;
                        _saveService.Save();
                        _logger?.Log(LogSeverity.Info, "[ADMIN] Cleared cloud save sync timestamp.", "ADMIN");
                        ToastNotificationQueue.Instance.ShowToast("CHEAT ACTIVATED", "Cloud save sync cleared!", new Color(0.4f, 0.7f, 1f, 1f));
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.Z))
                {
                    // Z = Reset Economy (zero coins/gems)
                    if (_saveService != null)
                    {
                        _saveService.CurrentSaveData.Inventory.Coins = 0;
                        _saveService.CurrentSaveData.Inventory.Gems = 0;
                        _saveService.Save();
                        _logger?.Log(LogSeverity.Info, "[ADMIN] Economy reset: Coins and Diamonds zeroed.", "ADMIN");
                        ToastNotificationQueue.Instance.ShowToast("CHEAT ACTIVATED", "Economy reset to 0!", new Color(0.9f, 0.2f, 0.2f, 1f));
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.Q))
                {
                    // Q = Debug Remote Config (logs every current key/value)
                    if (_remoteConfigManager != null)
                    {
                        _logger?.Log(LogSeverity.Info,
                            $"[ADMIN] RemoteConfig: CoinMult={_remoteConfigManager.CoinRewardMultiplier}, GemMult={_remoteConfigManager.GemRewardMultiplier}, " +
                            $"DailyLoginCoins={_remoteConfigManager.DailyLoginBaseCoins}, ChallengeRotation={_remoteConfigManager.ChallengeRotationEnabled}, " +
                            $"DifficultyMult={_remoteConfigManager.GlobalDifficultyMultiplier}, AdBonusMult={_remoteConfigManager.RewardedAdCoinBonusMultiplier}", "ADMIN");
                        ToastNotificationQueue.Instance.ShowToast("REMOTE CONFIG", "Current values logged to console.", new Color(0.5f, 0.9f, 0.5f, 1f));
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.E))
                {
                    // E = Switch Live Events (cycles through the local schedule, including "none")
                    if (_liveEventService != null)
                    {
                        var allEvents = _liveEventService.GetAllScheduledEvents();
                        if (allEvents.Count == 0)
                        {
                            _logger?.Log(LogSeverity.Info, "[ADMIN] No live events defined in Resources/Events/live_events.json.", "ADMIN");
                            ToastNotificationQueue.Instance.ShowToast("LIVE EVENTS", "No events scheduled.", Color.gray);
                        }
                        else
                        {
                            var active = _liveEventService.GetActiveEvent();
                            int currentIdx = active != null ? allEvents.ToList().FindIndex(e => e.EventId == active.EventId) : -1;
                            int nextIdx = (currentIdx + 1) % (allEvents.Count + 1);
                            if (nextIdx == allEvents.Count)
                            {
                                _liveEventService.ForceActivateForTesting(null);
                                _logger?.Log(LogSeverity.Info, "[ADMIN] Live event override cleared.", "ADMIN");
                                ToastNotificationQueue.Instance.ShowToast("LIVE EVENTS", "Override cleared.", Color.gray);
                            }
                            else
                            {
                                var next = allEvents[nextIdx];
                                _liveEventService.ForceActivateForTesting(next.EventId);
                                _logger?.Log(LogSeverity.Info, $"[ADMIN] Forced live event active: {next.EventId}", "ADMIN");
                                ToastNotificationQueue.Instance.ShowToast("LIVE EVENTS", $"Forced: {next.DisplayName}", new Color(0.9f, 0.6f, 0.9f, 1f));
                            }
                        }
                    }
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.M))
                {
                    // M = Toggle the Sprint 14 performance monitor overlay (FPS/memory/frame time)
                    Tetriblox.Presentation.Diagnostics.PerformanceMonitor.ForceVisible = !Tetriblox.Presentation.Diagnostics.PerformanceMonitor.ForceVisible;
                    bool nowVisible = Tetriblox.Presentation.Diagnostics.PerformanceMonitor.ForceVisible;
                    _logger?.Log(LogSeverity.Info, $"[ADMIN] Performance monitor force-visible: {nowVisible}", "ADMIN");
                    ToastNotificationQueue.Instance.ShowToast("PERFORMANCE MONITOR", nowVisible ? "Overlay forced on." : "Overlay force-off (still shown in Editor/dev builds).", new Color(0.5f, 0.9f, 0.9f, 1f));
                }
                if (UnityEngine.Input.GetKeyDown(KeyCode.R))
                {
                    // R = cycle Quality Preset (QA testing only - never auto-applied to real players,
                    // see QualityManager's own doc comment for why)
                    QualityPreset next = (QualityPreset)(((int)QualityManager.CurrentPreset + 1) % 4);
                    QualityManager.Apply(next);
                    _logger?.Log(LogSeverity.Info, $"[ADMIN] Quality preset set to {next} (device tier: {DeviceProfile.CurrentTier}).", "ADMIN");
                    ToastNotificationQueue.Instance.ShowToast("QUALITY PRESET", $"{next} (device: {DeviceProfile.CurrentTier})", new Color(0.6f, 0.8f, 1f, 1f));
                }
            }
        }

        private void CreateUI()
        {
            bool isPortrait = Screen.width < Screen.height;
            float virtualWidth = isPortrait ? 1080f : 1920f;
            float virtualHeight = isPortrait ? 1920f : 1080f;

            if (UnityEngine.EventSystems.EventSystem.current == null)
            {
                GameObject eventSystemObj = new GameObject("EventSystem");
                eventSystemObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                eventSystemObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            _canvasObj = new GameObject("GameplayCanvas");
            Canvas canvas = _canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 15f;
            canvas.sortingOrder = 15;
            CanvasScaler scaler = _canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(virtualWidth, virtualHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _canvasObj.AddComponent<GraphicRaycaster>();

            Font titleFont = GetBestFont("Fonts/Outfit-Bold", "LegacyRuntime.ttf");
            Font bodyFont = GetBestFont("Fonts/Outfit-Regular", "LegacyRuntime.ttf");
            Font arialFont = bodyFont;

            // Setup Layout depending on orientation
            if (isPortrait)
            {
                // 1. Top Header panel (Stage indicator, Diamond/Coin currency, and Menu/Pause button)
                GameObject headerPanel = new GameObject("HeaderPanel", typeof(RectTransform), typeof(Image));
                headerPanel.transform.SetParent(_canvasObj.transform, false);
                RectTransform headerRt = headerPanel.GetComponent<RectTransform>();
                headerRt.anchorMin = new Vector2(0f, 1f);
                headerRt.anchorMax = new Vector2(1f, 1f);
                headerRt.pivot = new Vector2(0.5f, 1f);
                headerRt.anchoredPosition = new Vector2(0, -85);
                headerRt.sizeDelta = new Vector2(-40, 100);
                UIDesignSystem.StylePrimaryCard(headerPanel.GetComponent<Image>());

                // Stage/Level Indicator (e.g. STAGE 1) on the left
                GameObject stageObj = new GameObject("StageText", typeof(RectTransform), typeof(Text));
                stageObj.transform.SetParent(headerPanel.transform, false);
                _levelText = stageObj.GetComponent<Text>();
                _levelText.font = titleFont;
                _levelText.fontSize = UIDesignSystem.FontSizeHeader;
                _levelText.color = UIDesignSystem.TextAccentCyanColor;
                _levelText.alignment = TextAnchor.MiddleLeft;
                RectTransform stageRt = stageObj.GetComponent<RectTransform>();
                stageRt.anchorMin = new Vector2(0, 0.5f);
                stageRt.anchorMax = new Vector2(0, 0.5f);
                stageRt.pivot = new Vector2(0, 0.5f);
                stageRt.anchoredPosition = new Vector2(30, 0);
                stageRt.sizeDelta = new Vector2(300, 60);

                // Diamond/Coin Currency indicator in center
                GameObject coinObj = new GameObject("CoinText", typeof(RectTransform), typeof(Text));
                coinObj.transform.SetParent(headerPanel.transform, false);
                _hudCurrencyText = coinObj.GetComponent<Text>();
                _hudCurrencyText.text = "🪙 0   💎 0";
                _hudCurrencyText.font = titleFont;
                _hudCurrencyText.fontSize = UIDesignSystem.FontSizeSubheader;
                _hudCurrencyText.color = UIDesignSystem.TextAccentGoldColor;
                _hudCurrencyText.alignment = TextAnchor.MiddleCenter;
                RectTransform coinRt = coinObj.GetComponent<RectTransform>();
                coinRt.anchorMin = new Vector2(0.5f, 0.5f);
                coinRt.anchorMax = new Vector2(0.5f, 0.5f);
                coinRt.pivot = new Vector2(0.5f, 0.5f);
                coinRt.anchoredPosition = new Vector2(0, 0);
                coinRt.sizeDelta = new Vector2(380, 60);

                // Pause Button (Menu ☰) on the right
                GameObject pauseBtnObj = new GameObject("PauseButton", typeof(RectTransform), typeof(Image));
                pauseBtnObj.transform.SetParent(headerPanel.transform, false);
                RectTransform pauseRt = pauseBtnObj.GetComponent<RectTransform>();
                pauseRt.anchorMin = new Vector2(1, 0.5f);
                pauseRt.anchorMax = new Vector2(1, 0.5f);
                pauseRt.pivot = new Vector2(1, 0.5f);
                pauseRt.anchoredPosition = new Vector2(-20, 0);
                pauseRt.sizeDelta = new Vector2(76, 76);
                UIDesignSystem.StyleSecondaryCard(pauseBtnObj.GetComponent<Image>());
                
                TouchButtonJuice pauseJuice = pauseBtnObj.AddComponent<TouchButtonJuice>();
                pauseJuice.OnPressed = () => TogglePause();
                
                GameObject pauseTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                pauseTxtObj.transform.SetParent(pauseBtnObj.transform, false);
                Text pauseTxt = pauseTxtObj.GetComponent<Text>();
                pauseTxt.text = "☰";
                pauseTxt.font = bodyFont;
                pauseTxt.fontSize = 38;
                pauseTxt.color = Color.white;
                pauseTxt.alignment = TextAnchor.MiddleCenter;
                RectTransform pauseTxtRt = pauseTxtObj.GetComponent<RectTransform>();
                pauseTxtRt.anchorMin = Vector2.zero;
                pauseTxtRt.anchorMax = Vector2.one;
                pauseTxtRt.sizeDelta = Vector2.zero;

                // 2. Stats row - three individually pilled cards (SCORE/LINES/TIME) instead of one
                // flat bar with divider lines, matching a more modern stat-badge look.
                const float statsRowWidth = 934f;
                const float statsPillGap = 23f;
                const float statsPillWidth = (statsRowWidth - 2f * statsPillGap) / 3f;
                const float statsPillHeight = 125f;

                Text CreateMetricPill(string label, int colIndex, string initialValue)
                {
                    float centerX = -statsRowWidth * 0.5f + colIndex * (statsPillWidth + statsPillGap) + statsPillWidth * 0.5f;

                    GameObject pillObj = new GameObject($"StatPill_{label}", typeof(RectTransform), typeof(Image));
                    pillObj.transform.SetParent(_canvasObj.transform, false);
                    RectTransform pillRt = pillObj.GetComponent<RectTransform>();
                    pillRt.anchorMin = new Vector2(0.5f, 1f);
                    pillRt.anchorMax = new Vector2(0.5f, 1f);
                    pillRt.pivot = new Vector2(0.5f, 1f);
                    pillRt.anchoredPosition = new Vector2(centerX, -205);
                    pillRt.sizeDelta = new Vector2(statsPillWidth, statsPillHeight);
                    UIDesignSystem.StyleSecondaryCard(pillObj.GetComponent<Image>(), true);

                    // Label (top)
                    GameObject lblObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
                    lblObj.transform.SetParent(pillObj.transform, false);
                    Text lbl = lblObj.GetComponent<Text>();
                    lbl.text = label;
                    if (colIndex == 2)
                    {
                        _timeLabelText = lbl;
                    }
                    lbl.font = titleFont;
                    lbl.fontSize = 18;
                    lbl.color = new Color(0.7f, 0.75f, 0.85f, 0.8f);
                    lbl.alignment = TextAnchor.MiddleCenter;
                    RectTransform lblRt = lblObj.GetComponent<RectTransform>();
                    lblRt.anchorMin = new Vector2(0.5f, 1f);
                    lblRt.anchorMax = new Vector2(0.5f, 1f);
                    lblRt.pivot = new Vector2(0.5f, 1f);
                    lblRt.anchoredPosition = new Vector2(0, -18);
                    lblRt.sizeDelta = new Vector2(statsPillWidth - 10, 30);

                    // Value (bottom)
                    GameObject valObj = new GameObject("ValueText", typeof(RectTransform), typeof(Text));
                    valObj.transform.SetParent(pillObj.transform, false);
                    Text valTxt = valObj.GetComponent<Text>();
                    valTxt.text = initialValue;
                    valTxt.font = titleFont;
                    valTxt.fontSize = 28;
                    valTxt.color = Color.white;
                    valTxt.alignment = TextAnchor.MiddleCenter;
                    RectTransform valRt = valObj.GetComponent<RectTransform>();
                    valRt.anchorMin = new Vector2(0.5f, 1f);
                    valRt.anchorMax = new Vector2(0.5f, 1f);
                    valRt.pivot = new Vector2(0.5f, 1f);
                    valRt.anchoredPosition = new Vector2(0, -52);
                    valRt.sizeDelta = new Vector2(statsPillWidth - 10, 48);

                    return valTxt;
                }

                _scoreText = CreateMetricPill("SCORE", 0, "0");
                _linesText = CreateMetricPill("LINES", 1, "0");
                _timeText = CreateMetricPill("TIME", 2, "00:00");

                // 3. GOALS Card (Below stats bar) - hidden during active play; the Pause overlay's
                // "STAGE OBJECTIVES" card (fed by the same _lastUiObjectivesText) is the only place
                // this shows now, keeping the live HUD uncluttered.
                GameObject goalsPanel = new GameObject("GoalsPanel", typeof(RectTransform), typeof(Image));
                goalsPanel.transform.SetParent(_canvasObj.transform, false);
                goalsPanel.SetActive(false);
                RectTransform goalsRt = goalsPanel.GetComponent<RectTransform>();
                goalsRt.anchorMin = new Vector2(0.5f, 1.0f);
                goalsRt.anchorMax = new Vector2(0.5f, 1.0f);
                goalsRt.pivot = new Vector2(0.5f, 1.0f);
                goalsRt.anchoredPosition = new Vector2(0, -345);
                goalsRt.sizeDelta = new Vector2(934, 125);
                UIDesignSystem.StyleSecondaryCard(goalsPanel.GetComponent<Image>());

                GameObject goalsTitleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
                goalsTitleObj.transform.SetParent(goalsPanel.transform, false);
                Text goalsTitle = goalsTitleObj.GetComponent<Text>();
                goalsTitle.text = "GOALS";
                goalsTitle.font = titleFont;
                goalsTitle.fontSize = 20;
                goalsTitle.color = UIDesignSystem.TextAccentCyanColor;
                goalsTitle.alignment = TextAnchor.MiddleLeft;
                RectTransform goalsTitleRt = goalsTitleObj.GetComponent<RectTransform>();
                goalsTitleRt.anchorMin = new Vector2(0f, 0.5f);
                goalsTitleRt.anchorMax = new Vector2(0f, 0.5f);
                goalsTitleRt.pivot = new Vector2(0f, 0.5f);
                goalsTitleRt.anchoredPosition = new Vector2(30, 0);
                goalsTitleRt.sizeDelta = new Vector2(160, 60);

                GameObject goalsStatusObj = new GameObject("StatusText", typeof(RectTransform), typeof(Text));
                goalsStatusObj.transform.SetParent(goalsPanel.transform, false);
                _goalsStatusText = goalsStatusObj.GetComponent<Text>();
                _goalsStatusText.font = bodyFont;
                _goalsStatusText.fontSize = 24;
                _goalsStatusText.color = Color.white;
                _goalsStatusText.alignment = TextAnchor.MiddleLeft;
                RectTransform goalsStatusRt = goalsStatusObj.GetComponent<RectTransform>();
                goalsStatusRt.anchorMin = Vector2.zero;
                goalsStatusRt.anchorMax = Vector2.one;
                goalsStatusRt.offsetMin = new Vector2(210, 8);
                goalsStatusRt.offsetMax = new Vector2(-20, -8);

                // 4. Board Visual Background Frame (Centered with left bias to balance sidebar)
                GameObject boardFrame = new GameObject("BoardFrame", typeof(RectTransform), typeof(Image), typeof(Canvas));
                boardFrame.transform.SetParent(_canvasObj.transform, false);
                Canvas bfCanvas = boardFrame.GetComponent<Canvas>();
                bfCanvas.overrideSorting = true;
                bfCanvas.sortingOrder = -5;
                RectTransform boardFrameRt = boardFrame.GetComponent<RectTransform>();
                boardFrameRt.anchorMin = new Vector2(0.5f, 0.5f);
                boardFrameRt.anchorMax = new Vector2(0.5f, 0.5f);
                boardFrameRt.pivot = new Vector2(0.5f, 0.5f);
                // Full vertical budget (1080x1920 reference resolution, canvas center at Y=0):
                // stat pills' bottom edge sits at Y=630, the control buttons' top edge at Y=-797 -
                // 1427 units total to divide between this card, the boosters row below it, and
                // 20px breathing-room gaps on both sides of each (630-(-797) = 1427 =
                // 20 + 1267(board) + 20 + 100(boosters) + 20). NOTE: the card's HEIGHT here is only
                // the background visual - the actual rendered grid's size is driven by the card's
                // WIDTH instead (Align3DPresenters sets CellSize = frameWidth*0.98/10, and this is
                // a 10x20 grid, so real grid height = frameWidth*1.96). A prior pass shrank only
                // the height field, leaving the actual grid rendering past the shortened card and
                // overlapping the boosters row below it - width is what actually controls both
                // dimensions here.
                boardFrameRt.anchoredPosition = new Vector2(-120, -24);
                boardFrameRt.sizeDelta = new Vector2(630, 1267);
                UIDesignSystem.StyleSecondaryCard(boardFrame.GetComponent<Image>());

                // 5. NEXT Sidebar Panel (Premium Card wrapper holding 2 preview slots)
                GameObject nextCardObj = new GameObject("NextCard", typeof(RectTransform), typeof(Image), typeof(Canvas));
                nextCardObj.transform.SetParent(_canvasObj.transform, false);
                Canvas ncCanvas = nextCardObj.GetComponent<Canvas>();
                ncCanvas.overrideSorting = true;
                ncCanvas.sortingOrder = -5;
                RectTransform nextCardRt = nextCardObj.GetComponent<RectTransform>();
                nextCardRt.anchorMin = new Vector2(0.5f, 0.5f);
                nextCardRt.anchorMax = new Vector2(0.5f, 0.5f);
                nextCardRt.pivot = new Vector2(0.5f, 0.5f);
                nextCardRt.anchoredPosition = new Vector2(360, 420);
                nextCardRt.sizeDelta = new Vector2(200, 380);
                UIDesignSystem.StylePrimaryCard(nextCardObj.GetComponent<Image>());

                GameObject nextTitleObj = new GameObject("NextTitle", typeof(RectTransform), typeof(Text));
                nextTitleObj.transform.SetParent(nextCardObj.transform, false);
                Text nextTitle = nextTitleObj.GetComponent<Text>();
                nextTitle.text = "NEXT";
                nextTitle.font = titleFont;
                nextTitle.fontSize = UIDesignSystem.FontSizeSubheader;
                nextTitle.color = UIDesignSystem.TextAccentCyanColor;
                nextTitle.alignment = TextAnchor.MiddleCenter;
                RectTransform nextTitleRt = nextTitleObj.GetComponent<RectTransform>();
                nextTitleRt.anchorMin = new Vector2(0.5f, 1f);
                nextTitleRt.anchorMax = new Vector2(0.5f, 1f);
                nextTitleRt.pivot = new Vector2(0.5f, 1f);
                nextTitleRt.anchoredPosition = new Vector2(0, -16);
                nextTitleRt.sizeDelta = new Vector2(180, 40);

                for (int n = 0; n < 2; n++)
                {
                    GameObject nextBox = new GameObject($"NextBox_{n}", typeof(RectTransform), typeof(Image), typeof(Canvas));
                    nextBox.transform.SetParent(_canvasObj.transform, false);
                    Canvas nbCanvas = nextBox.GetComponent<Canvas>();
                    nbCanvas.overrideSorting = true;
                    nbCanvas.sortingOrder = -5;
                    RectTransform nextBoxRt = nextBox.GetComponent<RectTransform>();
                    nextBoxRt.anchorMin = new Vector2(0.5f, 0.5f);
                    nextBoxRt.anchorMax = new Vector2(0.5f, 0.5f);
                    nextBoxRt.pivot = new Vector2(0.5f, 0.5f);
                    nextBoxRt.anchoredPosition = new Vector2(360, 500 - n * 160);
                    nextBoxRt.sizeDelta = new Vector2(140, 140);
                    UIDesignSystem.StyleSecondaryCard(nextBox.GetComponent<Image>());
                }

                // 6. HOLD Sidebar Panel (Premium Card wrapper holding 1 preview slot) — Clickable to trigger Hold
                GameObject holdCardObj = new GameObject("HoldCard", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Canvas));
                holdCardObj.transform.SetParent(_canvasObj.transform, false);
                Canvas hcCanvas = holdCardObj.GetComponent<Canvas>();
                hcCanvas.overrideSorting = true;
                hcCanvas.sortingOrder = -5;
                RectTransform holdCardRt = holdCardObj.GetComponent<RectTransform>();
                holdCardRt.anchorMin = new Vector2(0.5f, 0.5f);
                holdCardRt.anchorMax = new Vector2(0.5f, 0.5f);
                holdCardRt.pivot = new Vector2(0.5f, 0.5f);
                holdCardRt.anchoredPosition = new Vector2(360, 80);
                holdCardRt.sizeDelta = new Vector2(200, 220);
                UIDesignSystem.StylePrimaryCard(holdCardObj.GetComponent<Image>());

                TouchButtonJuice holdCardJuice = holdCardObj.AddComponent<TouchButtonJuice>();
                holdCardJuice.OnPressed = () => DispatchCommand(new HoldCommand());

                GameObject holdTitleObj = new GameObject("HoldTitle", typeof(RectTransform), typeof(Text));
                holdTitleObj.transform.SetParent(holdCardObj.transform, false);
                Text holdTitle = holdTitleObj.GetComponent<Text>();
                holdTitle.text = "HOLD";
                holdTitle.font = titleFont;
                holdTitle.fontSize = UIDesignSystem.FontSizeSubheader;
                holdTitle.color = UIDesignSystem.TextAccentGoldColor;
                holdTitle.alignment = TextAnchor.MiddleCenter;
                RectTransform holdTitleRt = holdTitleObj.GetComponent<RectTransform>();
                holdTitleRt.anchorMin = new Vector2(0.5f, 1f);
                holdTitleRt.anchorMax = new Vector2(0.5f, 1f);
                holdTitleRt.pivot = new Vector2(0.5f, 1f);
                holdTitleRt.anchoredPosition = new Vector2(0, -16);
                holdTitleRt.sizeDelta = new Vector2(180, 40);

                GameObject holdBox = new GameObject("HoldBox", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Canvas));
                holdBox.transform.SetParent(_canvasObj.transform, false);
                Canvas hbCanvas = holdBox.GetComponent<Canvas>();
                hbCanvas.overrideSorting = true;
                hbCanvas.sortingOrder = -5;
                RectTransform holdBoxRt = holdBox.GetComponent<RectTransform>();
                holdBoxRt.anchorMin = new Vector2(0.5f, 0.5f);
                holdBoxRt.anchorMax = new Vector2(0.5f, 0.5f);
                holdBoxRt.pivot = new Vector2(0.5f, 0.5f);
                holdBoxRt.anchoredPosition = new Vector2(360, 40);
                holdBoxRt.sizeDelta = new Vector2(140, 140);
                UIDesignSystem.StyleSecondaryCard(holdBox.GetComponent<Image>());

                TouchButtonJuice holdBoxJuice = holdBox.AddComponent<TouchButtonJuice>();
                holdBoxJuice.OnPressed = () => DispatchCommand(new HoldCommand());

                // 6.5 BOOSTERS strip - a single horizontal row above the control buttons, instead
                // of a tall sidebar card competing with Next/Hold for the same vertical space.
                GameObject boostersCardObj = new GameObject("BoostersCard", typeof(RectTransform), typeof(Image), typeof(Canvas));
                boostersCardObj.transform.SetParent(_canvasObj.transform, false);
                Canvas bcCanvas = boostersCardObj.GetComponent<Canvas>();
                bcCanvas.overrideSorting = true;
                bcCanvas.sortingOrder = -5;
                RectTransform boostersCardRt = boostersCardObj.GetComponent<RectTransform>();
                boostersCardRt.anchorMin = new Vector2(0.5f, 0.5f);
                boostersCardRt.anchorMax = new Vector2(0.5f, 0.5f);
                boostersCardRt.pivot = new Vector2(0.5f, 0.5f);
                // Y=-727, height=100: board's bottom edge is at -657 (Y=-24, height=1267 -> bottom
                // = -24-633.5), so this leaves a real ~20px gap above it, and its own bottom edge
                // (-727-50=-777) leaves a matching ~20px gap above the control buttons' top edge
                // (-797) - see the full budget comment on BoardFrame above.
                boostersCardRt.anchoredPosition = new Vector2(0, -727);
                boostersCardRt.sizeDelta = new Vector2(934, 100);
                UIDesignSystem.StylePrimaryCard(boostersCardObj.GetComponent<Image>());

                string[] boosterIds = { "Undo", "Hammer", "Bomb", "Shuffle", "Freeze", "Hint" };
                const float boosterBtnW = 140f;
                const float boosterBtnH = 82f;
                const float boosterPitch = 150f;
                float boosterStartX = -boosterPitch * (boosterIds.Length - 1) / 2f;

                for (int i = 0; i < boosterIds.Length; i++)
                {
                    string bId = boosterIds[i];
                    float posX = boosterStartX + i * boosterPitch;

                    GameObject bBtnObj = new GameObject(bId + "Btn", typeof(RectTransform), typeof(Image), typeof(Button));
                    bBtnObj.transform.SetParent(boostersCardObj.transform, false);
                    RectTransform bBtnRt = bBtnObj.GetComponent<RectTransform>();
                    bBtnRt.anchorMin = new Vector2(0.5f, 0.5f);
                    bBtnRt.anchorMax = new Vector2(0.5f, 0.5f);
                    bBtnRt.pivot = new Vector2(0.5f, 0.5f);
                    bBtnRt.anchoredPosition = new Vector2(posX, 0);
                    bBtnRt.sizeDelta = new Vector2(boosterBtnW, boosterBtnH);

                    Image bImg = bBtnObj.GetComponent<Image>();
                    UIDesignSystem.StyleSecondaryCard(bImg);

                    GameObject bIconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                    bIconObj.transform.SetParent(bBtnObj.transform, false);
                    Image bIcon = bIconObj.GetComponent<Image>();
                    bIcon.sprite = GetBoosterIcon(bId);
                    bIcon.color = Color.white;
                    RectTransform bIconRt = bIconObj.GetComponent<RectTransform>();
                    bIconRt.anchorMin = new Vector2(0.5f, 1f);
                    bIconRt.anchorMax = new Vector2(0.5f, 1f);
                    bIconRt.pivot = new Vector2(0.5f, 1f);
                    bIconRt.anchoredPosition = new Vector2(0, -6);
                    bIconRt.sizeDelta = new Vector2(34, 34);

                    GameObject bTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                    bTxtObj.transform.SetParent(bBtnObj.transform, false);
                    Text bTxt = bTxtObj.GetComponent<Text>();
                    bTxt.text = "×3";
                    bTxt.font = titleFont;
                    bTxt.fontSize = 14;
                    bTxt.color = Color.white;
                    bTxt.alignment = TextAnchor.MiddleCenter;
                    RectTransform bTxtRt = bTxtObj.GetComponent<RectTransform>();
                    bTxtRt.anchorMin = new Vector2(0f, 0f);
                    bTxtRt.anchorMax = new Vector2(1f, 0.32f);
                    bTxtRt.sizeDelta = Vector2.zero;

                    string capturedId = bId;
                    TouchButtonJuice bJuice = bBtnObj.AddComponent<TouchButtonJuice>();
                    bJuice.OnPressed = () => UseBooster(capturedId);

                    _boosterButtons[bId] = (bBtnObj.GetComponent<Button>(), bTxt, bImg, bIcon);
                }

                // 7. Juicy Touch Control Buttons at bottom
                float ctrlY = -860f;
                float ctrlBtnW = 172f;
                float ctrlBtnH = 126f;
                float ctrlSpacing = 18f;
                float ctrlStartX = -380f;

                Color ctrlBgColor = UIDesignSystem.PrimaryCardColor;
                Color ctrlAccent = new Color(0.42f, 0.35f, 0.85f, 1f); // Purple accent for Rotate/Drop

                CreateTouchButton(_canvasObj.transform, "LeftBtn", "Left", ctrlBgColor, 
                    new Vector2(ctrlStartX + 0 * (ctrlBtnW + ctrlSpacing), ctrlY), ctrlBtnW, ctrlBtnH, 44, 
                    () => DispatchCommand(new MoveLeftCommand()), titleFont, true);

                CreateTouchButton(_canvasObj.transform, "DownBtn", "Down", ctrlBgColor,
                    new Vector2(ctrlStartX + 1 * (ctrlBtnW + ctrlSpacing), ctrlY), ctrlBtnW, ctrlBtnH, 44,
                    () => DispatchCommand(new SoftDropCommand()), titleFont, true);

                CreateTouchButton(_canvasObj.transform, "RightBtn", "Right", ctrlBgColor,
                    new Vector2(ctrlStartX + 2 * (ctrlBtnW + ctrlSpacing), ctrlY), ctrlBtnW, ctrlBtnH, 44,
                    () => DispatchCommand(new MoveRightCommand()), titleFont, true);

                CreateTouchButton(_canvasObj.transform, "RotateBtn", "Rotate", ctrlAccent,
                    new Vector2(ctrlStartX + 3 * (ctrlBtnW + ctrlSpacing), ctrlY), ctrlBtnW, ctrlBtnH, 44,
                    () => DispatchCommand(new RotateCommand(1)), titleFont, false);

                CreateTouchButton(_canvasObj.transform, "HardDropBtn", "HardDrop", ctrlAccent,
                    new Vector2(ctrlStartX + 4 * (ctrlBtnW + ctrlSpacing), ctrlY), ctrlBtnW, ctrlBtnH, 44,
                    () => DispatchCommand(new HardDropCommand()), titleFont, false);
            }
            else
            {
                // LANDSCAPE LAYOUT: HUD panel on the left side
                GameObject hudPanel = new GameObject("HUDBar", typeof(RectTransform), typeof(Image));
                hudPanel.transform.SetParent(_canvasObj.transform, false);
                RectTransform hudRt = hudPanel.GetComponent<RectTransform>();
                hudRt.anchorMin = new Vector2(0f, 0.5f);
                hudRt.anchorMax = new Vector2(0f, 0.5f);
                hudRt.pivot = new Vector2(0f, 0.5f);
                hudRt.anchoredPosition = new Vector2(50, 0);
                hudRt.sizeDelta = new Vector2(450, 980);
                hudPanel.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.15f, 1f);

                // Stats Text
                GameObject statsObj = new GameObject("StatsText", typeof(RectTransform), typeof(Text));
                statsObj.transform.SetParent(hudPanel.transform, false);
                _scoreText = statsObj.GetComponent<Text>();
                _scoreText.font = arialFont;
                _scoreText.fontSize = 24;
                _scoreText.color = Color.white;
                _scoreText.alignment = TextAnchor.UpperLeft;
                RectTransform statsRt = statsObj.GetComponent<RectTransform>();
                statsRt.anchoredPosition = new Vector2(40, -40);
                statsRt.sizeDelta = new Vector2(370, 300);

                // Booster HUD line
                GameObject boosterObj = new GameObject("BoosterText", typeof(RectTransform), typeof(Text));
                boosterObj.transform.SetParent(hudPanel.transform, false);
                _boosterStatsText = boosterObj.GetComponent<Text>();
                _boosterStatsText.font = arialFont;
                _boosterStatsText.fontSize = 22;
                _boosterStatsText.color = new Color(0.8f, 0.8f, 0.8f, 1f);
                _boosterStatsText.alignment = TextAnchor.MiddleLeft;
                RectTransform boosterRt = boosterObj.GetComponent<RectTransform>();
                boosterRt.anchoredPosition = new Vector2(40, -320);
                boosterRt.sizeDelta = new Vector2(370, 50);

                string[] boosterIds = { "Undo", "Hammer", "Bomb", "Shuffle", "Freeze", "Hint" };

                int bIndex = 0;
                for (int row = 0; row < 3; row++)
                {
                    for (int col = 0; col < 2; col++)
                    {
                        if (bIndex >= boosterIds.Length) break;
                        string bId = boosterIds[bIndex];
                        bIndex++;

                        float posX = 40f + col * 200f;
                        float posY = -380f - row * 105f;

                        GameObject bBtnObj = new GameObject(bId + "Btn", typeof(RectTransform), typeof(Image), typeof(Button));
                        bBtnObj.transform.SetParent(hudPanel.transform, false);
                        RectTransform bBtnRt = bBtnObj.GetComponent<RectTransform>();
                        bBtnRt.anchorMin = new Vector2(0, 1);
                        bBtnRt.anchorMax = new Vector2(0, 1);
                        bBtnRt.pivot = new Vector2(0, 1);
                        bBtnRt.anchoredPosition = new Vector2(posX, posY);
                        bBtnRt.sizeDelta = new Vector2(170, 85);

                        Image bImg = bBtnObj.GetComponent<Image>();
                        UIDesignSystem.StyleSecondaryCard(bImg);

                        GameObject bIconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                        bIconObj.transform.SetParent(bBtnObj.transform, false);
                        Image bIcon = bIconObj.GetComponent<Image>();
                        bIcon.sprite = GetBoosterIcon(bId);
                        bIcon.color = Color.white;
                        RectTransform bIconRt = bIconObj.GetComponent<RectTransform>();
                        bIconRt.anchorMin = new Vector2(0.5f, 1f);
                        bIconRt.anchorMax = new Vector2(0.5f, 1f);
                        bIconRt.pivot = new Vector2(0.5f, 1f);
                        bIconRt.anchoredPosition = new Vector2(0, -8);
                        bIconRt.sizeDelta = new Vector2(38, 38);

                        GameObject bTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                        bTxtObj.transform.SetParent(bBtnObj.transform, false);
                        Text bTxt = bTxtObj.GetComponent<Text>();
                        bTxt.text = "×3";
                        bTxt.font = arialFont;
                        bTxt.fontSize = 16;
                        bTxt.color = Color.white;
                        bTxt.alignment = TextAnchor.MiddleCenter;
                        RectTransform bTxtRt = bTxtObj.GetComponent<RectTransform>();
                        bTxtRt.anchorMin = new Vector2(0f, 0f);
                        bTxtRt.anchorMax = new Vector2(1f, 0.3f);
                        bTxtRt.sizeDelta = Vector2.zero;

                        string capturedId = bId;
                        TouchButtonJuice bJuice = bBtnObj.AddComponent<TouchButtonJuice>();
                        bJuice.OnPressed = () => UseBooster(capturedId);

                        _boosterButtons[bId] = (bBtnObj.GetComponent<Button>(), bTxt, bImg, bIcon);
                    }
                }

                // Hint overlay text
                GameObject hintOverlayObj = new GameObject("HintOverlayText", typeof(RectTransform), typeof(Text));
                hintOverlayObj.transform.SetParent(hudPanel.transform, false);
                _hintOverlayText = hintOverlayObj.GetComponent<Text>();
                _hintOverlayText.font = arialFont;
                _hintOverlayText.fontSize = 22;
                _hintOverlayText.color = Color.yellow;
                _hintOverlayText.alignment = TextAnchor.MiddleLeft;
                RectTransform hintOverlayRt = hintOverlayObj.GetComponent<RectTransform>();
                hintOverlayRt.anchoredPosition = new Vector2(40, -460);
                hintOverlayRt.sizeDelta = new Vector2(370, 50);

                // Goals Box
                GameObject goalsTitleObj = new GameObject("GoalsTitle", typeof(RectTransform), typeof(Text));
                goalsTitleObj.transform.SetParent(hudPanel.transform, false);
                goalsTitleObj.SetActive(false);
                Text goalsTitle = goalsTitleObj.GetComponent<Text>();
                goalsTitle.text = "GOALS";
                goalsTitle.font = arialFont;
                goalsTitle.fontSize = 24;
                goalsTitle.color = new Color(1.0f, 0.6f, 0.0f, 1.0f);
                goalsTitle.alignment = TextAnchor.MiddleLeft;
                RectTransform goalsTitleRt = goalsTitleObj.GetComponent<RectTransform>();
                goalsTitleRt.anchoredPosition = new Vector2(40, -520);
                goalsTitleRt.sizeDelta = new Vector2(370, 40);

                GameObject goalsStatusObj = new GameObject("StatusText", typeof(RectTransform), typeof(Text));
                goalsStatusObj.transform.SetParent(hudPanel.transform, false);
                goalsStatusObj.SetActive(false);
                _goalsStatusText = goalsStatusObj.GetComponent<Text>();
                _goalsStatusText.font = arialFont;
                _goalsStatusText.fontSize = 22;
                _goalsStatusText.color = Color.white;
                _goalsStatusText.alignment = TextAnchor.MiddleLeft;
                RectTransform goalsStatusRt = goalsStatusObj.GetComponent<RectTransform>();
                goalsStatusRt.anchoredPosition = new Vector2(40, -600);
                goalsStatusRt.sizeDelta = new Vector2(370, 150);

                // Pause Button
                GameObject pauseBtnObj = new GameObject("PauseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                pauseBtnObj.transform.SetParent(hudPanel.transform, false);
                RectTransform pauseRt = pauseBtnObj.GetComponent<RectTransform>();
                pauseRt.anchoredPosition = new Vector2(40, -850);
                pauseRt.sizeDelta = new Vector2(370, 70);
                pauseBtnObj.GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.25f, 1f);
                
                GameObject pauseTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                pauseTxtObj.transform.SetParent(pauseBtnObj.transform, false);
                Text pauseTxt = pauseTxtObj.GetComponent<Text>();
                pauseTxt.text = "PAUSE (||)";
                pauseTxt.font = arialFont;
                pauseTxt.fontSize = 24;
                pauseTxt.color = Color.white;
                pauseTxt.alignment = TextAnchor.MiddleCenter;
                RectTransform pauseTxtRt = pauseTxtObj.GetComponent<RectTransform>();
                pauseTxtRt.anchorMin = Vector2.zero;
                pauseTxtRt.anchorMax = Vector2.one;
                pauseTxtRt.sizeDelta = Vector2.zero;
                pauseBtnObj.GetComponent<Button>().onClick.AddListener(TogglePause);

                // Board Frame (Centered)
                GameObject boardFrame = new GameObject("BoardFrame", typeof(RectTransform), typeof(Image), typeof(Canvas));
                boardFrame.transform.SetParent(_canvasObj.transform, false);
                Canvas bfCanvas = boardFrame.GetComponent<Canvas>();
                bfCanvas.overrideSorting = true;
                bfCanvas.sortingOrder = -5;
                RectTransform boardFrameRt = boardFrame.GetComponent<RectTransform>();
                boardFrameRt.anchorMin = new Vector2(0.5f, 0.5f);
                boardFrameRt.anchorMax = new Vector2(0.5f, 0.5f);
                boardFrameRt.pivot = new Vector2(0.5f, 0.5f);
                boardFrameRt.anchoredPosition = new Vector2(100, 0);
                boardFrameRt.sizeDelta = new Vector2(510, 1010);
                boardFrame.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.15f, 0.3f);

                // HOLD frame on the left — Clickable to trigger Hold
                GameObject holdFrame = new GameObject("HoldFrame", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Canvas));
                holdFrame.transform.SetParent(_canvasObj.transform, false);
                Canvas hcCanvas = holdFrame.GetComponent<Canvas>();
                hcCanvas.overrideSorting = true;
                hcCanvas.sortingOrder = -5;
                RectTransform holdFrameRt = holdFrame.GetComponent<RectTransform>();
                holdFrameRt.anchorMin = new Vector2(0.5f, 0.5f);
                holdFrameRt.anchorMax = new Vector2(0.5f, 0.5f);
                holdFrameRt.pivot = new Vector2(0.5f, 0.5f);
                holdFrameRt.anchoredPosition = new Vector2(-260, 200);
                holdFrameRt.sizeDelta = new Vector2(160, 160);
                holdFrame.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.15f, 0.8f);

                TouchButtonJuice holdFrameJuice = holdFrame.AddComponent<TouchButtonJuice>();
                holdFrameJuice.OnPressed = () => DispatchCommand(new HoldCommand());

                GameObject holdTitleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
                holdTitleObj.transform.SetParent(holdFrame.transform, false);
                Text holdTitle = holdTitleObj.GetComponent<Text>();
                holdTitle.text = "HOLD";
                holdTitle.font = arialFont;
                holdTitle.fontSize = 24;
                holdTitle.color = Color.white;
                holdTitle.alignment = TextAnchor.MiddleCenter;
                RectTransform holdTitleRt = holdTitleObj.GetComponent<RectTransform>();
                holdTitleRt.anchorMin = new Vector2(0.5f, 1f);
                holdTitleRt.anchorMax = new Vector2(0.5f, 1f);
                holdTitleRt.pivot = new Vector2(0.5f, 1f);
                holdTitleRt.anchoredPosition = new Vector2(0, -10);
                holdTitleRt.sizeDelta = new Vector2(140, 40);

                // NEXT queue frame on the right
                GameObject nextFrame = new GameObject("NextFrame", typeof(RectTransform), typeof(Image), typeof(Canvas));
                nextFrame.transform.SetParent(_canvasObj.transform, false);
                Canvas nfCanvas = nextFrame.GetComponent<Canvas>();
                nfCanvas.overrideSorting = true;
                nfCanvas.sortingOrder = -5;
                RectTransform nextFrameRt = nextFrame.GetComponent<RectTransform>();
                nextFrameRt.anchorMin = new Vector2(0.5f, 0.5f);
                nextFrameRt.anchorMax = new Vector2(0.5f, 0.5f);
                nextFrameRt.pivot = new Vector2(0.5f, 0.5f);
                nextFrameRt.anchoredPosition = new Vector2(460, 0);
                nextFrameRt.sizeDelta = new Vector2(160, 560);
                nextFrame.GetComponent<Image>().color = new Color(0.12f, 0.12f, 0.15f, 0.8f);

                GameObject nextTitleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
                nextTitleObj.transform.SetParent(nextFrame.transform, false);
                Text nextTitle = nextTitleObj.GetComponent<Text>();
                nextTitle.text = "NEXT";
                nextTitle.font = arialFont;
                nextTitle.fontSize = 24;
                nextTitle.color = Color.white;
                nextTitle.alignment = TextAnchor.MiddleCenter;
                RectTransform nextTitleRt = nextTitleObj.GetComponent<RectTransform>();
                nextTitleRt.anchorMin = new Vector2(0.5f, 1f);
                nextTitleRt.anchorMax = new Vector2(0.5f, 1f);
                nextTitleRt.pivot = new Vector2(0.5f, 1f);
                nextTitleRt.anchoredPosition = new Vector2(0, -10);
                nextTitleRt.sizeDelta = new Vector2(140, 40);
            }

            // 3D Presenter Repositioning based on layout orientation
            Camera cam = Camera.main;
            if (cam != null)
            {
                GameObject gridObj = GameObject.Find("GridPresenter");
                GameObject holdObj = GameObject.Find("HoldPresenter");
                GameObject queueObj = GameObject.Find("QueuePresenter");

                float ppu = 1920f / (2f * cam.orthographicSize);

                if (isPortrait)
                {
                    if (gridObj != null)
                    {
                        gridObj.transform.position = new Vector3(-120f / ppu, -100f / ppu, 0f);
                    }

                    if (holdObj != null)
                    {
                        holdObj.transform.position = new Vector3(360f / ppu, -180f / ppu, 0f);
                        HoldPresenter hp = holdObj.GetComponent<HoldPresenter>();
                        if (hp != null)
                        {
                            hp.CellSize = 0.6f;
                            hp.CellSpacing = 0.06f;
                        }
                    }

                    if (queueObj != null)
                    {
                        queueObj.transform.position = new Vector3(360f / ppu, 420f / ppu, 0f);
                        QueuePresenter qp = queueObj.GetComponent<QueuePresenter>();
                        if (qp != null)
                        {
                            qp.CellSize = 0.6f;
                            qp.CellSpacing = 0.06f;
                            qp.PieceSpacingY = 160f / ppu;
                        }
                    }
                }
                else
                {
                    if (gridObj != null)
                    {
                        gridObj.transform.position = Vector3.zero;
                    }

                    if (holdObj != null)
                    {
                        holdObj.transform.position = new Vector3(-7.0f, 4.0f, 0f);
                        HoldPresenter hp = holdObj.GetComponent<HoldPresenter>();
                        if (hp != null)
                        {
                            hp.CellSize = 0.6f;
                            hp.CellSpacing = 0.06f;
                        }
                    }

                    if (queueObj != null)
                    {
                        queueObj.transform.position = new Vector3(7.0f, 4.0f, 0f);
                        QueuePresenter qp = queueObj.GetComponent<QueuePresenter>();
                        if (qp != null)
                        {
                            qp.CellSize = 0.6f;
                            qp.CellSpacing = 0.06f;
                            qp.PieceSpacingY = 3.0f;
                        }
                    }
                }
            }

            // Sprint 12 Phase 2 accessibility: scale up the HUD text players read most during
            // play (score/lines/level) rather than attempting a risky project-wide font-size
            // retrofit across every menu screen.
            ApplyLargeTextModeToHud();

            // Create Popups / Overlays
            CreateOverlayScreens(isPortrait, arialFont);

            // Sprint 14: respect notches/Dynamic Island/gesture-nav insets on the gameplay HUD.
            // Only touches this UI canvas - the board itself is rendered world-space (GridPresenter
            // SpriteRenderers), never a Canvas child, so this cannot shrink/affect the board.
            if (_canvasObj != null)
            {
                SafeAreaController.WrapExistingChildren(_canvasObj.transform);
            }
        }

        private void ApplyLargeTextModeToHud()
        {
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            bool largeText = bootstrapper?.Container.Resolve<Services.Save.ISaveService>()?.CurrentSaveData.Settings.LargeTextMode ?? false;
            if (!largeText) return;

            const float scale = 1.25f;
            if (_scoreText != null) _scoreText.fontSize = Mathf.RoundToInt(_scoreText.fontSize * scale);
            if (_linesText != null) _linesText.fontSize = Mathf.RoundToInt(_linesText.fontSize * scale);
            if (_levelText != null) _levelText.fontSize = Mathf.RoundToInt(_levelText.fontSize * scale);
        }

        private Text CreateBoosterButton(Transform parent, string name, string label, Color color, Vector2 pos, UnityEngine.Events.UnityAction action, float width = 200, float height = 60)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image));
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1);
            rt.anchorMax = new Vector2(0, 1);
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, height);

            Image img = btnObj.GetComponent<Image>();
            UIDesignSystem.StyleSecondaryCard(img);

            TouchButtonJuice juice = btnObj.AddComponent<TouchButtonJuice>();
            juice.OnPressed = () => action.Invoke();

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(btnObj.transform, false);
            Text txt = txtObj.GetComponent<Text>();
            txt.text = label;
            txt.font = GetBestFont("Fonts/Outfit-Bold", "LegacyRuntime.ttf");
            txt.fontSize = UIDesignSystem.FontSizeSmall;
            txt.color = UIDesignSystem.TextAccentCyanColor;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;

            return txt;
        }

        private GameObject CreateMetricBox(Transform parent, string name, string label, Vector2 pos, float width, float height, out Text valueTxt, Font font)
        {
            GameObject boxObj = new GameObject(name, typeof(RectTransform), typeof(Image));
            boxObj.transform.SetParent(parent, false);
            RectTransform boxRt = boxObj.GetComponent<RectTransform>();
            boxRt.anchorMin = new Vector2(0.5f, 1f);
            boxRt.anchorMax = new Vector2(0.5f, 1f);
            boxRt.pivot = new Vector2(0.5f, 1f);
            boxRt.anchoredPosition = pos;
            boxRt.sizeDelta = new Vector2(width, height);
            
            Image img = boxObj.GetComponent<Image>();
            UIDesignSystem.StylePrimaryCard(img);

            GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObj.transform.SetParent(boxObj.transform, false);
            Text lbl = labelObj.GetComponent<Text>();
            lbl.text = label;
            lbl.font = font;
            lbl.fontSize = UIDesignSystem.FontSizeSmall;
            lbl.color = UIDesignSystem.TextSecondaryColor;
            lbl.alignment = TextAnchor.MiddleCenter;
            RectTransform labelRt = labelObj.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0.5f, 1f);
            labelRt.anchorMax = new Vector2(0.5f, 1f);
            labelRt.pivot = new Vector2(0.5f, 1f);
            labelRt.anchoredPosition = new Vector2(0, -12);
            labelRt.sizeDelta = new Vector2(width - 16, 30);

            GameObject valueObj = new GameObject("ValueText", typeof(RectTransform), typeof(Text));
            valueObj.transform.SetParent(boxObj.transform, false);
            valueTxt = valueObj.GetComponent<Text>();
            valueTxt.font = font;
            valueTxt.fontSize = UIDesignSystem.FontSizeSubheader;
            valueTxt.color = UIDesignSystem.TextPrimaryColor;
            valueTxt.alignment = TextAnchor.MiddleCenter;
            valueTxt.resizeTextForBestFit = true;
            valueTxt.resizeTextMinSize = 14;
            valueTxt.resizeTextMaxSize = 32;

            RectTransform valRt = valueObj.GetComponent<RectTransform>();
            valRt.anchorMin = new Vector2(0f, 0f);
            valRt.anchorMax = new Vector2(1f, 0f);
            valRt.pivot = new Vector2(0.5f, 0f);
            valRt.anchoredPosition = new Vector2(0, 10);
            valRt.sizeDelta = new Vector2(0, height - 42);

            return boxObj;
        }

        private void CreateTouchButton(Transform parent, string name, string label, Color color, Vector2 pos, float width, float height, int fontSize, UnityEngine.Events.UnityAction action, Font font, bool enableRepeat = false)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image));
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(width, height);

            Image img = btnObj.GetComponent<Image>();
            img.color = color;

            TouchButtonJuice juice = btnObj.AddComponent<TouchButtonJuice>();
            juice.EnableLongPressRepeat = enableRepeat;
            juice.OnPressed = () => action.Invoke();
            if (enableRepeat) juice.OnRepeated = () => action.Invoke();

            bool isIcon = label == "Left" || label == "Right" || label == "Down" || label == "Rotate" || label == "HardDrop";
            if (isIcon)
            {
                GameObject iconObj = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(btnObj.transform, false);
                Image iconImg = iconObj.GetComponent<Image>();
                iconImg.sprite = GetProceduralIconSprite(label);
                iconImg.color = Color.white;

                RectTransform iconRt = iconObj.GetComponent<RectTransform>();
                iconRt.anchorMin = new Vector2(0.5f, 0.5f);
                iconRt.anchorMax = new Vector2(0.5f, 0.5f);
                iconRt.pivot = new Vector2(0.5f, 0.5f);
                float iconSize = Mathf.Min(width, height) * 0.55f;
                iconRt.sizeDelta = new Vector2(iconSize, iconSize);
                iconRt.anchoredPosition = Vector2.zero;
            }
            else
            {
                GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtObj.transform.SetParent(btnObj.transform, false);
                Text txt = txtObj.GetComponent<Text>();
                txt.text = label;
                txt.font = font;
                txt.fontSize = fontSize;
                txt.color = Color.white;
                txt.alignment = TextAnchor.MiddleCenter;

                RectTransform txtRt = txtObj.GetComponent<RectTransform>();
                txtRt.anchorMin = Vector2.zero;
                txtRt.anchorMax = Vector2.one;
                txtRt.sizeDelta = Vector2.zero;
            }
        }

        private void CreateOverlayScreens(bool isPortrait, Font font)
        {
            // 0. Boss health bar - fully self-wiring (resolves IEventBus via Bootstrapper and
            // subscribes to BossHpChangedEvent/BossDefeatedEvent itself in its own Start()), stays
            // hidden until a boss level actually fires those events. CreateOverlayScreens can run
            // more than once per GameController instance (RestartLevel -> LoadSelectedLevel does
            // not reload the scene), so guard against adding a duplicate subscriber.
            if (GetComponent<BossHealthBarPresenter>() == null)
            {
                gameObject.AddComponent<BossHealthBarPresenter>();
            }

            // 1. Pause Overlay
            _pauseOverlayObj = new GameObject("PauseOverlay", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
            _pauseOverlayObj.transform.SetParent(_canvasObj!.transform, false);
            Canvas pauseCanvas = _pauseOverlayObj.GetComponent<Canvas>();
            pauseCanvas.overrideSorting = true;
            pauseCanvas.sortingOrder = 20;
            _pauseOverlayObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.82f);
            RectTransform pRt = _pauseOverlayObj.GetComponent<RectTransform>();
            pRt.anchorMin = Vector2.zero;
            pRt.anchorMax = Vector2.one;
            pRt.sizeDelta = Vector2.zero;

            GameObject pBox = new GameObject("Box", typeof(RectTransform), typeof(Image));
            pBox.transform.SetParent(_pauseOverlayObj.transform, false);
            UIDesignSystem.StylePrimaryCard(pBox.GetComponent<Image>());
            RectTransform pbRt = pBox.GetComponent<RectTransform>();
            pbRt.sizeDelta = new Vector2(620, 740);

            GameObject pTitle = new GameObject("Title", typeof(RectTransform), typeof(Text));
            pTitle.transform.SetParent(pBox.transform, false);
            Text pTxt = pTitle.GetComponent<Text>();
            pTxt.text = "GAME PAUSED";
            pTxt.font = font;
            pTxt.fontSize = UIDesignSystem.FontSizeHeader;
            pTxt.color = UIDesignSystem.TextAccentCyanColor;
            pTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform ptRt = pTitle.GetComponent<RectTransform>();
            ptRt.anchoredPosition = new Vector2(0, 240);
            ptRt.sizeDelta = new Vector2(500, 60);

            // Add Stage Objectives (Goals) inside Pause Menu
            GameObject pauseGoalsTitleObj = new GameObject("GoalsTitle", typeof(RectTransform), typeof(Text));
            pauseGoalsTitleObj.transform.SetParent(pBox.transform, false);
            Text pauseGoalsTitle = pauseGoalsTitleObj.GetComponent<Text>();
            pauseGoalsTitle.text = "STAGE OBJECTIVES";
            pauseGoalsTitle.font = font;
            pauseGoalsTitle.fontSize = 20;
            pauseGoalsTitle.color = UIDesignSystem.TextAccentCyanColor;
            pauseGoalsTitle.alignment = TextAnchor.MiddleCenter;
            RectTransform pGoalsTitleRt = pauseGoalsTitleObj.GetComponent<RectTransform>();
            pGoalsTitleRt.anchoredPosition = new Vector2(0, 150);
            pGoalsTitleRt.sizeDelta = new Vector2(500, 40);

            GameObject pauseGoalsStatusObj = new GameObject("GoalsStatus", typeof(RectTransform), typeof(Text));
            pauseGoalsStatusObj.transform.SetParent(pBox.transform, false);
            _pauseGoalsText = pauseGoalsStatusObj.GetComponent<Text>();
            _pauseGoalsText.font = font;
            _pauseGoalsText.fontSize = 22;
            _pauseGoalsText.color = Color.white;
            _pauseGoalsText.alignment = TextAnchor.MiddleCenter;
            RectTransform pGoalsStatusRt = pauseGoalsStatusObj.GetComponent<RectTransform>();
            pGoalsStatusRt.anchoredPosition = new Vector2(0, 60);
            pGoalsStatusRt.sizeDelta = new Vector2(500, 100);

            CreateOverlayButton(pBox.transform, "ResumeBtn", "Resume", new Vector2(0, -50), () => TogglePause());
            CreateOverlayButton(pBox.transform, "RestartBtn", "Restart Level", new Vector2(0, -140), () => RestartLevel());
            CreateOverlayButton(pBox.transform, "QuitBtn", "Quit to Map", new Vector2(0, -230), () => ReturnToWorldMap());
            // Sprint 15: quick access to Settings without leaving the level.
            CreateOverlayButton(pBox.transform, "SettingsBtn", "Settings", new Vector2(0, -320), () =>
            {
                Font titleFont = GetBestFont("Fonts/Outfit-Bold", "LegacyRuntime.ttf");
                SettingsPresenter.Create(_canvasObj!.transform, _boosterShopManager, _missionManager, titleFont, font);
            });

            _pauseOverlayObj.SetActive(false);

            // 2. Victory Overlay
            _victoryOverlayObj = new GameObject("VictoryOverlay", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
            _victoryOverlayObj.transform.SetParent(_canvasObj.transform, false);
            Canvas victoryCanvas = _victoryOverlayObj.GetComponent<Canvas>();
            victoryCanvas.overrideSorting = true;
            victoryCanvas.sortingOrder = 20;
            _victoryOverlayObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
            RectTransform vRt = _victoryOverlayObj.GetComponent<RectTransform>();
            vRt.anchorMin = Vector2.zero;
            vRt.anchorMax = Vector2.one;
            vRt.sizeDelta = Vector2.zero;

            GameObject vBox = new GameObject("Box", typeof(RectTransform), typeof(Image));
            vBox.transform.SetParent(_victoryOverlayObj.transform, false);
            UIDesignSystem.StylePrimaryCard(vBox.GetComponent<Image>());
            RectTransform vbRt = vBox.GetComponent<RectTransform>();
            vbRt.sizeDelta = new Vector2(720, 620);

            GameObject vTitle = new GameObject("Title", typeof(RectTransform), typeof(Text));
            vTitle.transform.SetParent(vBox.transform, false);
            Text vTxt = vTitle.GetComponent<Text>();
            vTxt.text = "VICTORY!";
            vTxt.font = font;
            vTxt.fontSize = 46;
            vTxt.color = UIDesignSystem.TextAccentCyanColor;
            vTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform vtRt = vTitle.GetComponent<RectTransform>();
            vtRt.anchoredPosition = new Vector2(0, 220);
            vtRt.sizeDelta = new Vector2(500, 60);

            // Sprint 15: 3 individually-animated star icons (staggered PopIn on reveal) instead
            // of a plain "★★☆" string baked into the summary text below.
            GameObject starsRowObj = new GameObject("StarsRow", typeof(RectTransform));
            starsRowObj.transform.SetParent(vBox.transform, false);
            RectTransform starsRowRt = starsRowObj.GetComponent<RectTransform>();
            starsRowRt.anchoredPosition = new Vector2(0, 170);
            starsRowRt.sizeDelta = new Vector2(500, 60);
            for (int i = 0; i < 3; i++)
            {
                GameObject starObj = new GameObject($"Star{i}", typeof(RectTransform), typeof(Text));
                starObj.transform.SetParent(starsRowObj.transform, false);
                Text starIconTxt = starObj.GetComponent<Text>();
                starIconTxt.font = font;
                starIconTxt.fontSize = 44;
                starIconTxt.alignment = TextAnchor.MiddleCenter;
                RectTransform starIconRt = starObj.GetComponent<RectTransform>();
                starIconRt.anchoredPosition = new Vector2((i - 1) * 90f, 0);
                starIconRt.sizeDelta = new Vector2(80, 70);
            }

            GameObject starsLabel = new GameObject("Stars", typeof(RectTransform), typeof(Text));
            starsLabel.transform.SetParent(vBox.transform, false);
            Text starsTxt = starsLabel.GetComponent<Text>();
            starsTxt.font = font;
            starsTxt.fontSize = 24;
            starsTxt.color = Color.white;
            starsTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform starsRt = starsLabel.GetComponent<RectTransform>();
            starsRt.anchoredPosition = new Vector2(0, 50);
            starsRt.sizeDelta = new Vector2(560, 160);

            CreateOverlayButton(vBox.transform, "MapBtn", "Return to Map", new Vector2(0, 0), () => ReturnToWorldMap());
            CreateOverlayButton(vBox.transform, "RestartBtn", "Restart Level", new Vector2(0, -110), () => RestartLevel());

            _victoryOverlayObj.SetActive(false);

            // 3. Failure Overlay
            _failureOverlayObj = new GameObject("FailureOverlay", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
            _failureOverlayObj.transform.SetParent(_canvasObj.transform, false);
            Canvas failureCanvas = _failureOverlayObj.GetComponent<Canvas>();
            failureCanvas.overrideSorting = true;
            failureCanvas.sortingOrder = 20;
            _failureOverlayObj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.85f);
            RectTransform fRt = _failureOverlayObj.GetComponent<RectTransform>();
            fRt.anchorMin = Vector2.zero;
            fRt.anchorMax = Vector2.one;
            fRt.sizeDelta = Vector2.zero;

            GameObject fBox = new GameObject("Box", typeof(RectTransform), typeof(Image));
            fBox.transform.SetParent(_failureOverlayObj.transform, false);
            UIDesignSystem.StylePrimaryCard(fBox.GetComponent<Image>());
            RectTransform fbRt = fBox.GetComponent<RectTransform>();
            fbRt.sizeDelta = new Vector2(720, 620);

            GameObject fTitle = new GameObject("Title", typeof(RectTransform), typeof(Text));
            fTitle.transform.SetParent(fBox.transform, false);
            Text fTxt = fTitle.GetComponent<Text>();
            fTxt.text = "FAILED";
            fTxt.font = font;
            fTxt.fontSize = 46;
            fTxt.color = new Color(1.0f, 0.35f, 0.4f, 1f);
            fTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform ftRt = fTitle.GetComponent<RectTransform>();
            ftRt.anchoredPosition = new Vector2(0, 230);
            ftRt.sizeDelta = new Vector2(500, 60);

            GameObject fReason = new GameObject("ReasonText", typeof(RectTransform), typeof(Text));
            fReason.transform.SetParent(fBox.transform, false);
            Text fReasonTxt = fReason.GetComponent<Text>();
            fReasonTxt.text = "Out of Moves";
            fReasonTxt.font = font;
            fReasonTxt.fontSize = 28;
            fReasonTxt.color = new Color(0.78f, 0.8f, 0.88f, 0.85f);
            fReasonTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform frRt = fReason.GetComponent<RectTransform>();
            frRt.anchoredPosition = new Vector2(0, 160);
            frRt.sizeDelta = new Vector2(500, 50);

            // Sprint 15: a deterministic retry tip (same level -> same tip, no re-roll on each retry).
            GameObject fTipCard = new GameObject("TipCard", typeof(RectTransform), typeof(Image));
            fTipCard.transform.SetParent(fBox.transform, false);
            UIDesignSystem.StyleSecondaryCard(fTipCard.GetComponent<Image>(), false);
            fTipCard.GetComponent<Image>().color = new Color(0.14f, 0.16f, 0.24f, 0.9f);
            RectTransform fTipCardRt = fTipCard.GetComponent<RectTransform>();
            fTipCardRt.anchoredPosition = new Vector2(0, 85);
            fTipCardRt.sizeDelta = new Vector2(600, 100);

            GameObject fTip = new GameObject("TipText", typeof(RectTransform), typeof(Text));
            fTip.transform.SetParent(fTipCard.transform, false);
            Text fTipTxt = fTip.GetComponent<Text>();
            fTipTxt.font = font;
            fTipTxt.fontSize = 22;
            fTipTxt.color = new Color(0.9f, 0.85f, 0.6f, 1f);
            fTipTxt.alignment = TextAnchor.MiddleCenter;
            RectTransform fTipRt = fTip.GetComponent<RectTransform>();
            fTipRt.anchorMin = Vector2.zero;
            fTipRt.anchorMax = Vector2.one;
            fTipRt.sizeDelta = new Vector2(-40, -20);

            CreateOverlayButton(fBox.transform, "RetryBtn", "Try Again", new Vector2(0, -30), () => RestartLevel());
            CreateOverlayButton(fBox.transform, "MapBtn", "Return to Map", new Vector2(0, -150), () => ReturnToWorldMap());

            _failureOverlayObj.SetActive(false);

            // 4. Admin Panel - dev/QA only, never constructed in release builds.
            if (Debug.isDebugBuild)
            {
                _adminPanelObj = new GameObject("AdminOverlay", typeof(RectTransform), typeof(Image), typeof(Canvas), typeof(GraphicRaycaster));
                _adminPanelObj.transform.SetParent(_canvasObj.transform, false);
                Canvas adminCanvas = _adminPanelObj.GetComponent<Canvas>();
                adminCanvas.overrideSorting = true;
                adminCanvas.sortingOrder = 20;
                UIDesignSystem.StyleSecondaryCard(_adminPanelObj.GetComponent<Image>());
                RectTransform adRt = _adminPanelObj.GetComponent<RectTransform>();
                adRt.anchorMin = new Vector2(1, 1);
                adRt.anchorMax = new Vector2(1, 1);
                adRt.pivot = new Vector2(1, 1);
                adRt.anchoredPosition = new Vector2(-40, -180);
                adRt.sizeDelta = new Vector2(400, 360);

                GameObject adTitle = new GameObject("Title", typeof(RectTransform), typeof(Text));
                adTitle.transform.SetParent(_adminPanelObj.transform, false);
                Text adTxt = adTitle.GetComponent<Text>();
                adTxt.text = "ADMIN CHEATS (F1)\nPress 'U' to Unlock levels\nPress 'K' to Refill keys\nPress 'W' to Force win\nPress 'T' to Advance timer\n-- Sprint 13 Online --\n'A' Fake Purchase  'F' Force Ad\n'O' Sim Offline  'Y' Clear Cloud\n'Z' Reset Economy  'Q' Debug Config\n'E' Switch Live Event";
                adTxt.font = font;
                adTxt.fontSize = UIDesignSystem.FontSizeSmall;
                adTxt.color = UIDesignSystem.TextAccentGoldColor;
                adTxt.alignment = TextAnchor.UpperLeft;
                RectTransform adtRt = adTitle.GetComponent<RectTransform>();
                adtRt.anchoredPosition = new Vector2(20, -20);
                adtRt.sizeDelta = new Vector2(360, 320);

                _adminPanelObj.SetActive(false);
            }
        }

        private void CreateOverlayButton(Transform parent, string name, string label, Vector2 pos, UnityEngine.Events.UnityAction action)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image));
            btnObj.transform.SetParent(parent, false);

            RectTransform rt = btnObj.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(420, 84);
            rt.anchoredPosition = pos;

            Image img = btnObj.GetComponent<Image>();
            UIDesignSystem.StyleButton(img, false);

            TouchButtonJuice juice = btnObj.AddComponent<TouchButtonJuice>();
            juice.OnPressed = () => action.Invoke();

            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtObj.transform.SetParent(btnObj.transform, false);
            Text txt = txtObj.GetComponent<Text>();
            txt.text = label;
            txt.font = GetBestFont("Fonts/Outfit-Bold", "LegacyRuntime.ttf");
            txt.fontSize = UIDesignSystem.FontSizeSubheader;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform txtRt = txtObj.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.sizeDelta = Vector2.zero;
        }

        private void UpdateUIState()
        {
            if (_canvasObj == null) return;

            bool isPortrait = Screen.width < Screen.height;

            if (isPortrait)
            {
                if (_scoreText != null)
                {
                    string scoreStr = _score.ToString();
                    if (scoreStr != _lastUiScoreText) { _scoreText.text = scoreStr; _lastUiScoreText = scoreStr; }
                }
                if (_linesText != null)
                {
                    string linesStr = _lines.ToString();
                    if (linesStr != _lastUiLinesText) { _linesText.text = linesStr; _lastUiLinesText = linesStr; }
                }
                string parsedStage = GetLevelDisplayString(WorldMapPresenter.SelectedLevelId);
                if (_levelText != null)
                {
                    string levelStr = $"✓ Stage {parsedStage}";
                    if (levelStr != _lastUiLevelText) { _levelText.text = levelStr; _lastUiLevelText = levelStr; }
                }
                if (_boosterStatsText != null && parsedStage != _lastUiBoosterStatsText)
                {
                    _boosterStatsText.text = parsedStage;
                    _lastUiBoosterStatsText = parsedStage;
                }
                if (_timeText != null)
                {
                    string timeStr;
                    if (_isTimerFrozen)
                    {
                        if (_timeLabelText != null && _timeLabelText.text != "FROZEN")
                        {
                            _timeLabelText.text = "FROZEN";
                        }
                        timeStr = $"❄️ {Mathf.CeilToInt(_freezeRemainingTime)}s";
                        _timeText.color = new Color(0.6f, 0.9f, 1.0f);
                    }
                    else if (_currentLevel != null && _currentLevel.PlacementLimit > 0)
                    {
                        if (_timeLabelText != null && _timeLabelText.text != "MOVES")
                        {
                            _timeLabelText.text = "MOVES";
                        }
                        _timeText.color = Color.white;
                        int movesLeft = _currentLevel.PlacementLimit - _placementsCount;
                        if (movesLeft < 0) movesLeft = 0;
                        timeStr = movesLeft.ToString();
                    }
                    else
                    {
                        if (_timeLabelText != null && _timeLabelText.text != "TIME")
                        {
                            _timeLabelText.text = "TIME";
                        }
                        _timeText.color = Color.white;
                        int mins = (int)_elapsedTimeSeconds / 60;
                        int secs = (int)_elapsedTimeSeconds % 60;
                        timeStr = $"{mins:D2}:{secs:D2}";
                    }

                    if (timeStr != _lastUiTimeText) { _timeText.text = timeStr; _lastUiTimeText = timeStr; }
                }
            }
            else
            {
                if (_scoreText != null)
                {
                    string timeStr = _isTimerFrozen ? $"Frozen: {Mathf.CeilToInt(_freezeRemainingTime)}s" : $"{(int)_elapsedTimeSeconds}s";
                    string combined = $"Puzzle Stage {WorldMapPresenter.SelectedLevelId.Substring(5)}\nScore: {_score}    Lines: {_lines}    Level: {_level}\nPlacements: {_placementsCount}    Time: {timeStr}";
                    if (combined != _lastUiScoreText) { _scoreText.text = combined; _lastUiScoreText = combined; }
                }
            }

            UpdateBoosterPresenterState();

            if (_hintOverlayText != null)
            {
                string hintStr = _hasHint ? $"Hint: Col {_hintBestX + 4}, Rot {_hintBestRot}" : "";
                if (hintStr != _lastUiHintText) { _hintOverlayText.text = hintStr; _lastUiHintText = hintStr; }
            }

            if (_puzzle != null)
            {
                // Cheap signature check first - only rebuild+reassign the concatenated status
                // string when an objective's progress/completion actually changed since last frame.
                var activeObjectives = _puzzle.Objectives.ActiveObjectives;
                bool objectivesChanged = activeObjectives.Count != _lastObjectiveSnapshot.Count;
                if (!objectivesChanged)
                {
                    for (int i = 0; i < activeObjectives.Count; i++)
                    {
                        var obj = activeObjectives[i];
                        var snap = _lastObjectiveSnapshot[i];
                        if (snap.type != obj.ObjectiveType || snap.current != obj.CurrentValue || snap.completed != obj.IsCompleted)
                        {
                            objectivesChanged = true;
                            break;
                        }
                    }
                }

                if (objectivesChanged)
                {
                    string text = "";
                    _lastObjectiveSnapshot.Clear();
                    foreach (var obj in activeObjectives)
                    {
                        string goalName = obj.ObjectiveType switch
                        {
                            "ClearLines" => "Clear Lines",
                            "DestroyObstacle" => obj.TargetItem switch
                            {
                                "IceBlock" => "Melt Ice",
                                "StoneBlock" => "Crush Stone",
                                "WoodBlock" => "Break Wood",
                                "LockedBlock" => "Unlock Blocks",
                                "KeyBlock" => "Clear Key",
                                _ => $"Destroy {obj.TargetItem}"
                            },
                            "CollectStars" => "Collect Stars",
                            "CollectColor" => $"Collect {obj.TargetItem}",
                            "ReachScore" => "Reach Score",
                            "ClearBoard" => "Clear Board",
                            _ => obj.ObjectiveType
                        };

                        string checkmark = obj.IsCompleted ? "✓ " : "• ";
                        text += $"{checkmark}{goalName} ({obj.CurrentValue}/{obj.TargetValue})   ";
                        _lastObjectiveSnapshot.Add((obj.ObjectiveType, obj.CurrentValue, obj.IsCompleted));
                    }

                    _lastUiObjectivesText = text.Trim();
                    if (_goalsStatusText != null) _goalsStatusText.text = _lastUiObjectivesText;
                    if (_pauseGoalsText != null) _pauseGoalsText.text = _lastUiObjectivesText;
                }
            }

            // 2. Active Screen toggles
            // 2. Active Screen toggles with pop-in animations
            if (_pauseOverlayObj != null)
            {
                if (!_pauseOverlayObj.activeSelf && _isPaused)
                {
                    _pauseOverlayObj.SetActive(true);
                    RectTransform? boxRt = _pauseOverlayObj.transform.Find("Box") as RectTransform;
                    if (boxRt != null) UIAnimation.PopIn(boxRt, 0.28f);
                }
                else if (_pauseOverlayObj.activeSelf && !_isPaused)
                {
                    _pauseOverlayObj.SetActive(false);
                }
            }

            if (_adminPanelObj != null) _adminPanelObj.SetActive(_isAdminPanelOpen);

            if (_victoryOverlayObj != null)
            {
                if (!_victoryOverlayObj.activeSelf && _isVictory)
                {
                    _victoryOverlayObj.SetActive(true);
                    RectTransform? boxRt = _victoryOverlayObj.transform.Find("Box") as RectTransform;
                    if (boxRt != null)
                    {
                        UIAnimation.PopIn(boxRt, 0.35f);
                        Color burstColor = _victoryStars == 3 ? new Color(1f, 0.85f, 0.2f) : new Color(0.4f, 0.9f, 1f);
                        UIParticleBurst.Spawn(boxRt, burstColor, count: 20, speed: 140f, size: 18f);
                    }

                    // Sprint 15: staggered per-star reveal instead of all 3 appearing at once.
                    Transform? starsRowT = _victoryOverlayObj.transform.Find("Box/StarsRow");
                    if (starsRowT != null)
                    {
                        StartCoroutine(RevealVictoryStars(starsRowT));
                    }

                    Text? starsText = _victoryOverlayObj.transform.Find("Box/Stars")?.GetComponent<Text>();
                    if (starsText != null)
                    {
                        string outcomeText = _victoryStars == 3 ? "PERFECT!" : "LEVEL COMPLETE!";

                        string objectivesSummary = "";
                        if (_puzzle != null)
                        {
                            foreach (var obj in _puzzle.Objectives.ActiveObjectives)
                            {
                                string goalName = obj.ObjectiveType switch
                                {
                                    "ClearLines" => "Lines Cleared",
                                    "DestroyObstacle" => obj.TargetItem switch
                                    {
                                        "IceBlock" => "Ice Cleared",
                                        "StoneBlock" => "Stones Crushed",
                                        "WoodBlock" => "Wood Broken",
                                        "LockedBlock" => "Blocks Unlocked",
                                        "KeyBlock" => "Key Found",
                                        _ => $"{obj.TargetItem} Destroyed"
                                    },
                                    "CollectStars" => "Stars Collected",
                                    "CollectColor" => $"{obj.TargetItem} Collected",
                                    "ReachScore" => "Score Target Met",
                                    "ClearBoard" => "Board Cleared",
                                    _ => obj.ObjectiveType
                                };
                                objectivesSummary += $"✓ {goalName} ({obj.CurrentValue}/{obj.TargetValue})\n";
                            }
                        }

                        starsText.text = $"<color=#00e6ff>{outcomeText}</color>\n\nObjectives:\n{objectivesSummary.TrimEnd()}\n\nMoves Used: {_placementsCount}\nTime: {(int)_elapsedTimeSeconds}s";
                    }
                }
                else if (_victoryOverlayObj.activeSelf && !_isVictory)
                {
                    _victoryOverlayObj.SetActive(false);
                }
            }

            if (_failureOverlayObj != null)
            {
                if (!_failureOverlayObj.activeSelf && _isGameOver)
                {
                    _failureOverlayObj.SetActive(true);
                    RectTransform? boxRt = _failureOverlayObj.transform.Find("Box") as RectTransform;
                    if (boxRt != null)
                    {
                        UIAnimation.PopIn(boxRt, 0.35f);
                        StartCoroutine(UIAnimation.ShakeRect(boxRt, 0.35f, 10f));
                    }

                    Text? reasonTxt = _failureOverlayObj.transform.Find("Box/ReasonText")?.GetComponent<Text>();
                    if (reasonTxt != null)
                    {
                        reasonTxt.text = string.IsNullOrEmpty(_gameOverReason) ? "Grid Overflow" : _gameOverReason;
                    }

                    Text? tipTxt = _failureOverlayObj.transform.Find("Box/TipCard/TipText")?.GetComponent<Text>();
                    if (tipTxt != null)
                    {
                        tipTxt.text = GetRetryTipForLevel(WorldMapPresenter.SelectedLevelId);
                    }
                }
                else if (_failureOverlayObj.activeSelf && !_isGameOver)
                {
                    _failureOverlayObj.SetActive(false);
                }
            }
        }

        private void TogglePause()
        {
            _isPaused = !_isPaused;
            if (_stateMachine != null)
            {
                if (_isPaused) _stateMachine.TransitionTo<PauseState>();
                else _stateMachine.TransitionTo<GameplayState>();
            }
        }

        private void RestartLevel()
        {
            LoadSelectedLevel();
        }

        private void ReturnToWorldMap()
        {
            if (_stateMachine != null)
            {
                _stateMachine.TransitionTo<WorldMapState>();
            }
            // Sprint 15: consistent fade instead of a raw scene cut - this is the most frequently
            // used player-facing transition in the app (every Victory/Failure/Pause "Return to Map").
            SceneTransition.LoadScene("WorldMap");
        }

        private void OnDestroy()
        {
            if (_engine != null)
            {
                _engine.OnTickIncremented -= OnTickIncrementedHandler;
            }

            if (_eventBus != null)
            {
                _eventBus.Unsubscribe<LineClearedEvent>(OnLineCleared);
                _eventBus.Unsubscribe<PieceLockedEvent>(OnPieceLocked);
                _eventBus.Unsubscribe<VictoryEvent>(OnVictoryEvent);
                _eventBus.Unsubscribe<FailureEvent>(OnFailureEvent);
                _eventBus.Unsubscribe<ExecuteBoosterActionEvent>(OnExecuteBoosterAction);
                _eventBus.Unsubscribe<ExecuteTargetedBoosterEvent>(OnExecuteTargetedBooster);
                _eventBus.Unsubscribe<TargetModeEvent>(OnTargetModeChanged);
                _eventBus.Unsubscribe<SaveHistoryEvent>(OnSaveHistory);
            }
            if (_boosterManager != null)
            {
                _boosterManager.Dispose();
            }
        }

        private Font GetBestFont(string customPath, string fallbackBuiltin)
        {
            Font f = Resources.Load<Font>(customPath);
            if (f != null) return f;

            f = (Font)Resources.GetBuiltinResource(typeof(Font), fallbackBuiltin);
            if (f != null) return f;

            f = (Font)Resources.GetBuiltinResource(typeof(Font), "Arial.ttf");
            if (f != null) return f;

            f = (Font)Resources.GetBuiltinResource(typeof(Font), "LegacyRuntime.ttf");
            if (f != null) return f;

            Font[] allFonts = Resources.FindObjectsOfTypeAll<Font>();
            if (allFonts != null && allFonts.Length > 0)
            {
                foreach (var font in allFonts)
                {
                    if (font != null && !string.IsNullOrEmpty(font.name)) return font;
                }
            }

            // Ultimate fallback: create font from OS
            f = Font.CreateDynamicFontFromOSFont("Arial", 16);
            if (f != null) return f;

            string[] osNames = Font.GetOSInstalledFontNames();
            if (osNames != null && osNames.Length > 0)
            {
                f = Font.CreateDynamicFontFromOSFont(osNames[0], 16);
                if (f != null) return f;
            }

            return new Font();
        }

        private Dictionary<string, Sprite> _proceduralIconCache = new Dictionary<string, Sprite>();

        private void DrawLine(Texture2D tex, Vector2 p1, Vector2 p2, float thickness, Color color)
        {
            int size = tex.width;
            float step = 1.0f / Mathf.Max(Mathf.Max(1.0f, Mathf.Abs(p2.x - p1.x)), Mathf.Abs(p2.y - p1.y));
            for (float t = 0f; t <= 1.0f; t += step)
            {
                Vector2 p = Vector2.Lerp(p1, p2, t);
                for (int dx = -Mathf.RoundToInt(thickness * 0.5f); dx <= Mathf.RoundToInt(thickness * 0.5f); dx++)
                {
                    for (int dy = -Mathf.RoundToInt(thickness * 0.5f); dy <= Mathf.RoundToInt(thickness * 0.5f); dy++)
                    {
                        int px = Mathf.RoundToInt(p.x) + dx;
                        int py = Mathf.RoundToInt(p.y) + dy;
                        if (px >= 0 && px < size && py >= 0 && py < size)
                        {
                            tex.SetPixel(px, py, color);
                        }
                    }
                }
            }
        }

        private Sprite GetProceduralIconSprite(string iconName)
        {
            if (_proceduralIconCache.TryGetValue(iconName, out var cached)) return cached;

            int size = 64;
            Texture2D tex = new Texture2D(size, size);
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    tex.SetPixel(x, y, new Color(0, 0, 0, 0));
                }
            }

            if (iconName == "Left")
            {
                // Thin modern pointing-left chevron
                DrawLine(tex, new Vector2(21, 32), new Vector2(38, 16), 3.5f, Color.white);
                DrawLine(tex, new Vector2(21, 32), new Vector2(38, 48), 3.5f, Color.white);
            }
            else if (iconName == "Right")
            {
                // Thin modern pointing-right chevron
                DrawLine(tex, new Vector2(43, 32), new Vector2(26, 16), 3.5f, Color.white);
                DrawLine(tex, new Vector2(43, 32), new Vector2(26, 48), 3.5f, Color.white);
            }
            else if (iconName == "Down")
            {
                // Thin modern pointing-down chevron
                DrawLine(tex, new Vector2(32, 21), new Vector2(16, 38), 3.5f, Color.white);
                DrawLine(tex, new Vector2(32, 21), new Vector2(48, 38), 3.5f, Color.white);
            }
            else if (iconName == "Rotate")
            {
                // Thin modern clockwise circle arrow
                float rInner = 14f;
                float rOuter = 17.5f;
                for (int x = 0; x < size; x++)
                {
                    for (int y = 0; y < size; y++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(32, 32));
                        if (d >= rInner && d <= rOuter)
                        {
                            float angle = Mathf.Atan2(y - 32, x - 32) * Mathf.Rad2Deg;
                            // Leave a gap at the top (from 30 to 110 degrees)
                            if (angle < 30 || angle > 110)
                            {
                                tex.SetPixel(x, y, Color.white);
                            }
                        }
                    }
                }
                // Arrow tip pointing downwards and left
                DrawLine(tex, new Vector2(46, 38), new Vector2(37, 43), 3.5f, Color.white);
                DrawLine(tex, new Vector2(46, 38), new Vector2(47, 26), 3.5f, Color.white);
            }
            else if (iconName == "HardDrop")
            {
                // Thin double chevron pointing down
                DrawLine(tex, new Vector2(32, 33), new Vector2(17, 48), 3.5f, Color.white);
                DrawLine(tex, new Vector2(32, 33), new Vector2(47, 48), 3.5f, Color.white);

                DrawLine(tex, new Vector2(32, 16), new Vector2(17, 31), 3.5f, Color.white);
                DrawLine(tex, new Vector2(32, 16), new Vector2(47, 31), 3.5f, Color.white);
            }
            else
            {
                for (int x = 20; x < 44; x++)
                    for (int y = 20; y < 44; y++)
                        tex.SetPixel(x, y, Color.white);
            }

            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _proceduralIconCache[iconName] = sprite;
            return sprite;
        }

        // The 3D presenter alignment below only needs to keep re-running for a short settle window
        // after (re)starting or an aspect-ratio change (e.g. device rotation) - Canvas/layout
        // rebuilds can take a frame or two before RectTransform world corners are reliable, so
        // retrying every frame for a short while is what makes this self-correcting. Once settled,
        // nothing here changes again until the aspect does, so continuing forever was wasted work:
        // up to 7 GameObject.Find() calls (a full scene hierarchy search each) plus RectTransform
        // corner math, 60+ times a second, for the entire time Gameplay was active - a real,
        // sustained CPU/thermal cost, dramatically worse still under Rosetta translation.
        private float _lastSeenAspect = float.NaN;
        private int _framesAtCurrentAspect;
        private const int AlignmentSettleFrames = 20; // ~0.33s at 60fps

        private void Align3DPresenters()
        {
            var cam = Camera.main;
            if (cam == null) return;

            float aspect = cam.aspect;
            bool isPortrait = aspect < 1.0f;

            if (isPortrait)
            {
                cam.orthographicSize = 12.0f / aspect;
                cam.transform.position = new Vector3(0, 0, -10);
            }
            else
            {
                cam.orthographicSize = 12.0f;
                cam.transform.position = new Vector3(0, 0, -10);
            }

            if (!Mathf.Approximately(aspect, _lastSeenAspect))
            {
                _lastSeenAspect = aspect;
                _framesAtCurrentAspect = 0;
            }

            if (_framesAtCurrentAspect >= AlignmentSettleFrames) return;
            _framesAtCurrentAspect++;

            GameObject gridObj = GameObject.Find("GridPresenter");
            GameObject holdObj = GameObject.Find("HoldPresenter");
            GameObject queueObj = GameObject.Find("QueuePresenter");

            if (isPortrait)
            {
                GameObject boardFrameObj = GameObject.Find("BoardFrame");
                GameObject nextBox0Obj = GameObject.Find("NextBox_0");
                GameObject nextBox1Obj = GameObject.Find("NextBox_1");
                GameObject holdBoxObj = GameObject.Find("HoldBox");

                if (boardFrameObj != null && gridObj != null)
                {
                    RectTransform rt = boardFrameObj.GetComponent<RectTransform>();
                    Vector3 wPos = rt.position;
                    gridObj.transform.position = new Vector3(wPos.x, wPos.y, 0f);

                    GridPresenter gp = gridObj.GetComponent<GridPresenter>();
                    if (gp != null)
                    {
                        Vector3[] corners = new Vector3[4];
                        rt.GetWorldCorners(corners);
                        Vector3 bottomLeft = corners[0];
                        Vector3 topRight = corners[2];
                        float frameW = topRight.x - bottomLeft.x;
                        gp.CellSize = (frameW * 0.98f) / 10f; // 10 columns, fill 98% of width for thin spacing
                        gp.CellSpacing = gp.CellSize * 0.012f;
                        gp.UpdateCellDimensions();
                    }
                }

                if (nextBox0Obj != null && queueObj != null)
                {
                    RectTransform rt = nextBox0Obj.GetComponent<RectTransform>();
                    Vector3 wPos = rt.position;
                    queueObj.transform.position = new Vector3(wPos.x, wPos.y, 0f);

                    QueuePresenter qp = queueObj.GetComponent<QueuePresenter>();
                    if (qp != null)
                    {
                        Vector3[] corners = new Vector3[4];
                        rt.GetWorldCorners(corners);
                        Vector3 bottomLeft = corners[0];
                        Vector3 topRight = corners[2];
                        float boxW = topRight.x - bottomLeft.x;
                        qp.CellSize = (boxW * 0.65f) / 4f; // fits a 4-block piece comfortably
                        qp.CellSpacing = qp.CellSize * 0.06f;

                        if (nextBox1Obj != null)
                        {
                            Vector3 pos0 = rt.position;
                            Vector3 pos1 = nextBox1Obj.GetComponent<RectTransform>().position;
                            qp.PieceSpacingY = pos0.y - pos1.y;
                        }
                    }
                }

                if (holdBoxObj != null && holdObj != null)
                {
                    RectTransform rt = holdBoxObj.GetComponent<RectTransform>();
                    Vector3 wPos = rt.position;
                    holdObj.transform.position = new Vector3(wPos.x, wPos.y, 0f);

                    HoldPresenter hp = holdObj.GetComponent<HoldPresenter>();
                    if (hp != null)
                    {
                        Vector3[] corners = new Vector3[4];
                        rt.GetWorldCorners(corners);
                        Vector3 bottomLeft = corners[0];
                        Vector3 topRight = corners[2];
                        float boxW = topRight.x - bottomLeft.x;
                        hp.CellSize = (boxW * 0.65f) / 4f;
                        hp.CellSpacing = hp.CellSize * 0.06f;
                    }
                }
            }
            else
            {
                // Landscape default positions
                if (gridObj != null)
                {
                    gridObj.transform.position = Vector3.zero;
                    GridPresenter gp = gridObj.GetComponent<GridPresenter>();
                    if (gp != null)
                    {
                        gp.CellSize = 1.0f;
                        gp.CellSpacing = 0.06f;
                        gp.UpdateCellDimensions();
                    }
                }

                if (holdObj != null)
                {
                    holdObj.transform.position = new Vector3(-7.0f, 4.0f, 0f);
                    HoldPresenter hp = holdObj.GetComponent<HoldPresenter>();
                    if (hp != null)
                    {
                        hp.CellSize = 0.6f;
                        hp.CellSpacing = 0.06f;
                    }
                }

                if (queueObj != null)
                {
                    queueObj.transform.position = new Vector3(7.0f, 4.0f, 0f);
                    QueuePresenter qp = queueObj.GetComponent<QueuePresenter>();
                    if (qp != null)
                    {
                        qp.CellSize = 0.6f;
                        qp.CellSpacing = 0.06f;
                        qp.PieceSpacingY = 3.0f;
                    }
                }
            }
        }

        public bool IsTargetModeActive => _boosterManager != null && _boosterManager.IsTargetMode;

        public void SubmitTargetCell(Vector2I pos)
        {
            _eventBus?.Publish(new CellClickedEvent(pos));
        }

        private void UseBooster(string id)
        {
            if (_inventoryService == null || _boosterManager == null) return;

            if (_inventoryService.GetBoosterCount(id) <= 0)
            {
                bool success = _inventoryService.BuyBoosterWithCoins(id);
                if (!success)
                {
                    FloatingFeedbackService.Instance?.CreateFloatingText(Vector3.zero, "Not enough coins!", Color.red, 1.2f);
                    return;
                }
                else
                {
                    FloatingFeedbackService.Instance?.CreateFloatingText(Vector3.zero, $"{id} Purchased!", Color.green, 1.1f);
                }
            }

            bool activated = _boosterManager.TryUseBooster(id);
            if (activated)
            {
                AudioManager.Instance?.PlayBooster();
                // --- Sprint 8: Track booster usage for missions ---
                _missionManager?.UpdateMissionProgress("UseBooster", 1);
                // --- Sprint 11: Track booster usage for the weekly challenge ---
                _weeklyChallengeManager?.UpdateProgress("UseBoosters", 1);
                _analyticsService?.LogEvent("booster_used", new Dictionary<string, object> { { "booster_id", id } });
            }
        }

        private void OnExecuteBoosterAction(ExecuteBoosterActionEvent evt)
        {
            string id = evt.BoosterId;
            _replayRecorder?.RecordCommand(id);
            if (id == "Undo")
            {
                if (_controllerHistory.Count > 0)
                {
                    bool engineUndone = _engine!.Undo();
                    if (engineUndone)
                    {
                        var state = _controllerHistory.Pop();
                        _score = state.Score;
                        _lines = state.Lines;
                        _level = state.Level;
                        _placementsCount = state.PlacementsCount;
                        _elapsedTimeSeconds = state.ElapsedTimeSeconds;
                        _comboStreak = state.ComboStreak;

                        if (_puzzle != null)
                        {
                            _puzzle.Objectives.RestoreObjectivesProgress(state.ObjectiveProgress);
                        }

                        _inventoryService?.ConsumeBooster("Undo");
                        AudioManager.Instance?.PlayUndo();
                        CameraEffectsService.Instance?.PlayPulse(3f);
                        FloatingFeedbackService.Instance?.CreateFloatingText(Vector3.up * 2, "UNDO!", Color.white, 1.2f);
                    }
                }
                else
                {
                    FloatingFeedbackService.Instance?.CreateFloatingText(Vector3.up * 2, "No moves to undo!", Color.red, 1.1f);
                }
            }
            else if (id == "Shuffle")
            {
                if (_engine!.PieceProvider is BagRandomPieceProvider bag)
                {
                    bag.ShuffleQueue();
                    _inventoryService?.ConsumeBooster("Shuffle");
                    AudioManager.Instance?.PlayShuffle();
                    CameraEffectsService.Instance?.PlayPulse(4f);
                    ParticlePresetManager.Instance?.PlayPresetEffect(EffectPreset.Magic, Vector3.up * 3);
                    FloatingFeedbackService.Instance?.CreateFloatingText(Vector3.up * 2, "QUEUE SHUFFLED!", Color.cyan, 1.2f);
                }
            }
            else if (id == "Freeze")
            {
                _isTimerFrozen = true;
                _freezeRemainingTime = 15f;
                _inventoryService?.ConsumeBooster("Freeze");
                AudioManager.Instance?.PlayFreeze();
                CameraEffectsService.Instance?.PlayFlash(new Color(0.6f, 0.9f, 1.0f, 0.4f), 0.5f);
                ParticlePresetManager.Instance?.PlayPresetEffect(EffectPreset.Ice, Vector3.up * 3);
                FloatingFeedbackService.Instance?.CreateFloatingText(Vector3.up * 2, "TIME FROZEN!", new Color(0.6f, 0.9f, 1.0f, 1f), 1.2f);
            }
            else if (id == "Hint")
            {
                bool gotHint = _engine!.GetHint(out int bestX, out RotationState bestRot);
                if (gotHint && _engine.ActivePiece != null)
                {
                    var gridPresenter = FindFirstObjectByType<GridPresenter>();
                    if (gridPresenter != null)
                    {
                        gridPresenter.ShowVisualHint(_engine.ActivePiece.Type, bestRot, bestX);
                        _inventoryService?.ConsumeBooster("Hint");
                        AudioManager.Instance?.PlayHint();
                        FloatingFeedbackService.Instance?.CreateFloatingText(Vector3.up * 2, "HINT ACTIVE!", Color.yellow, 1.2f);
                    }
                }
            }
        }

        private void OnExecuteTargetedBooster(ExecuteTargetedBoosterEvent evt)
        {
            _replayRecorder?.RecordCommand(evt.BoosterId, evt.TargetPosition.X, evt.TargetPosition.Y);
            Vector3 worldPos = new Vector3(evt.TargetPosition.X - 5f, evt.TargetPosition.Y - 10f, 0);
            
            if (evt.BoosterId == "Hammer")
            {
                _puzzle?.DestroyBlockAt(evt.TargetPosition);
                AudioManager.Instance?.PlayHammer();
                CameraEffectsService.Instance?.PlayImpact(0.12f);
                ParticlePresetManager.Instance?.PlayPresetEffect(EffectPreset.Destroy, worldPos);
                FloatingFeedbackService.Instance?.CreateFloatingText(worldPos, "SMASH!", Color.red, 1.2f);
            }
            else if (evt.BoosterId == "Bomb")
            {
                _puzzle?.Destroy3x3AreaAt(evt.TargetPosition);
                AudioManager.Instance?.PlayExplosion();
                CameraEffectsService.Instance?.PlayImpact(0.28f);
                ParticlePresetManager.Instance?.PlayPresetEffect(EffectPreset.Explosion, worldPos);
                FloatingFeedbackService.Instance?.CreateFloatingText(worldPos, "BOOM!", new Color(1f, 0.5f, 0f), 1.3f);
            }
        }

        private void OnTargetModeChanged(TargetModeEvent evt)
        {
            if (evt.IsActive)
            {
                FloatingFeedbackService.Instance?.CreateFloatingText(Vector3.up * 2, "TAP CELL TO ACTIVATE", Color.green, 1.1f);
            }
        }

        private void OnSaveHistory(SaveHistoryEvent evt)
        {
            List<int> objProgress = new List<int>();
            if (_puzzle != null)
            {
                objProgress = _puzzle.Objectives.GetObjectivesProgress();
            }

            _controllerHistory.Push(new ControllerHistoryState
            {
                Score = _score,
                Lines = _lines,
                Level = _level,
                PlacementsCount = _placementsCount,
                ElapsedTimeSeconds = _elapsedTimeSeconds,
                ComboStreak = _comboStreak,
                ObjectiveProgress = objProgress
            });

            if (_controllerHistory.Count > 20)
            {
                var temp = new List<ControllerHistoryState>(_controllerHistory);
                temp.Reverse();
                temp.RemoveAt(0);
                _controllerHistory.Clear();
                foreach (var s in temp) _controllerHistory.Push(s);
            }
        }

        private static readonly Dictionary<string, Sprite> _boosterIconCache = new();

        /// <summary>Procedural booster icon (white shape on transparent background, tinted via the
        /// Image component's own color) - replaces the old emoji-in-text buttons, which legacy
        /// uGUI Text doesn't reliably render across platforms/fonts. Same per-pixel-loop technique
        /// as BossHealthBarPresenter.GetBossIcon/SettingsPresenter.GetSettingsIcon, no art tool.</summary>
        private static Sprite GetBoosterIcon(string boosterId)
        {
            if (_boosterIconCache.TryGetValue(boosterId, out Sprite cached)) return cached;

            const int size = 48;
            Texture2D tex = new Texture2D(size, size);
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, 0f));

            Vector2 c = new Vector2(size / 2f, size / 2f);

            switch (boosterId)
            {
                case "Undo":
                    // Partial ring (270°) with a small arrowhead notch at the open end.
                    for (int x = 0; x < size; x++)
                    {
                        for (int y = 0; y < size; y++)
                        {
                            float dist = Vector2.Distance(new Vector2(x, y), c);
                            if (dist < size * 0.28f || dist > size * 0.42f) continue;
                            float angle = Mathf.Atan2(y - c.y, x - c.x) * Mathf.Rad2Deg;
                            if (angle < 0) angle += 360f;
                            if (angle >= 60f && angle <= 330f) tex.SetPixel(x, y, Color.white);
                        }
                    }
                    // Arrowhead near the gap's start (angle ~330-360).
                    for (int x = 0; x < size; x++)
                        for (int y = 0; y < size; y++)
                            if (Vector2.Distance(new Vector2(x, y), c + new Vector2(size * 0.30f, -size * 0.10f)) < size * 0.10f)
                                tex.SetPixel(x, y, Color.white);
                    break;

                case "Hammer":
                    // Horizontal head near the top, vertical handle below it.
                    for (int x = 0; x < size; x++)
                        for (int y = 0; y < size; y++)
                        {
                            bool inHead = x >= size * 0.18f && x <= size * 0.82f && y >= size * 0.62f && y <= size * 0.85f;
                            bool inHandle = x >= size * 0.42f && x <= size * 0.58f && y >= size * 0.10f && y <= size * 0.65f;
                            if (inHead || inHandle) tex.SetPixel(x, y, Color.white);
                        }
                    break;

                case "Bomb":
                    // Filled circle body plus a short diagonal fuse with a spark tip.
                    for (int x = 0; x < size; x++)
                        for (int y = 0; y < size; y++)
                            if (Vector2.Distance(new Vector2(x, y), c + new Vector2(0, -size * 0.06f)) < size * 0.34f)
                                tex.SetPixel(x, y, Color.white);
                    for (int i = 0; i < 10; i++)
                    {
                        int fx = Mathf.RoundToInt(c.x + size * 0.20f + i * 0.9f);
                        int fy = Mathf.RoundToInt(c.y + size * 0.30f + i * 0.9f);
                        if (fx >= 0 && fx < size && fy >= 0 && fy < size) tex.SetPixel(fx, fy, Color.white);
                    }
                    for (int x = 0; x < size; x++)
                        for (int y = 0; y < size; y++)
                            if (Vector2.Distance(new Vector2(x, y), c + new Vector2(size * 0.30f, size * 0.38f)) < size * 0.08f)
                                tex.SetPixel(x, y, Color.white);
                    break;

                case "Shuffle":
                    // Two crossing diagonal bars.
                    for (int x = 0; x < size; x++)
                        for (int y = 0; y < size; y++)
                        {
                            float da = Mathf.Abs((x - y));
                            float db = Mathf.Abs((size - 1 - x) - y);
                            if (da < size * 0.09f || db < size * 0.09f)
                            {
                                if (x > size * 0.1f && x < size * 0.9f && y > size * 0.1f && y < size * 0.9f)
                                    tex.SetPixel(x, y, Color.white);
                            }
                        }
                    break;

                case "Freeze":
                    // Six-spoke snowflake (asterisk of 3 lines through the center).
                    for (int x = 0; x < size; x++)
                    {
                        for (int y = 0; y < size; y++)
                        {
                            Vector2 p = new Vector2(x, y) - c;
                            float dist = p.magnitude;
                            if (dist > size * 0.42f) continue;
                            float angle = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                            if (angle < 0) angle += 180f;
                            float mod = angle % 60f;
                            if (mod < 6f || mod > 54f) tex.SetPixel(x, y, Color.white);
                        }
                    }
                    break;

                case "Hint":
                    // Lightbulb: circular bulb over a small rectangular base.
                    for (int x = 0; x < size; x++)
                        for (int y = 0; y < size; y++)
                        {
                            bool inBulb = Vector2.Distance(new Vector2(x, y), c + new Vector2(0, size * 0.06f)) < size * 0.28f;
                            bool inBase = x >= size * 0.38f && x <= size * 0.62f && y >= size * 0.12f && y <= size * 0.26f;
                            if (inBulb || inBase) tex.SetPixel(x, y, Color.white);
                        }
                    break;
            }

            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            _boosterIconCache[boosterId] = sprite;
            return sprite;
        }

        private void UpdateBoosterPresenterState()
        {
            if (_inventoryService == null || _boosterManager == null) return;

            string[] boosterIds = { "Undo", "Hammer", "Bomb", "Shuffle", "Freeze", "Hint" };

            for (int i = 0; i < boosterIds.Length; i++)
            {
                string bId = boosterIds[i];

                if (!_boosterButtons.TryGetValue(bId, out var widget)) continue;

                int count = _inventoryService.GetBoosterCount(bId);
                bool isUnlocked = true;
                var def = BoosterDatabase.Get(bId);
                if (def != null && _level < def.UnlockStage)
                {
                    isUnlocked = false;
                }

                if (!isUnlocked)
                {
                    widget.Text.text = $"Lvl {def?.UnlockStage}";
                    widget.Image.color = new Color(0.12f, 0.13f, 0.19f, 0.4f);
                    widget.Icon.color = new Color(1f, 1f, 1f, 0.35f);
                    widget.Button.interactable = false;
                }
                else if (count <= 0)
                {
                    widget.Text.text = $"{def?.CoinCost}c";
                    widget.Image.color = new Color(0.24f, 0.16f, 0.22f, 0.95f);
                    widget.Icon.color = UIDesignSystem.TextAccentGoldColor;
                    widget.Button.interactable = true;
                }
                else if (_boosterManager.ActiveBoosterId == bId)
                {
                    if (_boosterManager.IsTargetMode)
                    {
                        widget.Image.color = new Color(0.13f, 0.77f, 0.87f, 0.95f);
                        widget.Icon.color = Color.white;
                        widget.Text.text = "ACTIVE";
                    }
                    else
                    {
                        widget.Image.color = new Color(0.39f, 0.40f, 0.95f, 0.85f);
                        widget.Icon.color = Color.white;
                        widget.Text.text = $"×{count}";
                    }
                }
                else
                {
                    widget.Text.text = $"×{count}";
                    widget.Image.color = UIDesignSystem.SecondaryCardColor;
                    widget.Icon.color = Color.white;
                    widget.Button.interactable = true;
                }
            }
        }

        private string GetLevelDisplayString(string levelId)
        {
            if (string.IsNullOrEmpty(levelId)) return "1";
            string[] parts = levelId.Split('_');
            if (parts.Length >= 3 && levelId.StartsWith("level_"))
            {
                return $"{parts[parts.Length - 2]}-{parts[parts.Length - 1]}";
            }
            if (levelId.StartsWith("level") && int.TryParse(levelId.Substring(5), out int num))
            {
                return num.ToString();
            }
            return levelId;
        }
    }

    // Helper extension inside stubs to avoid assembly pollution
    internal static class PuzzleExtensions
    {
        public static IPieceProvider CreateObjectiveInstance_ConvertPieceList(this ObjectiveManager manager, System.Collections.Generic.List<string> sequence, Gameplay.Random.IRandomProvider rnd)
        {
            List<TetrominoType> types = new();
            foreach (string str in sequence)
            {
                if (System.Enum.TryParse<TetrominoType>(str.ToUpper(), out var t))
                {
                    types.Add(t);
                }
            }
            return new LevelSequencePieceProvider(types, new BagRandomPieceProvider(rnd));
        }
    }
}
