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
using Tetriblox.Puzzle;
using Tetriblox.Puzzle.Levels;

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
                var puzzleEngine = new PuzzleEngine(gameEngine, eventBus, logger);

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
    }
}
#endif
