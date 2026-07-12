using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Tetriblox.Infrastructure;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Services;
using Tetriblox.Services.Save;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Board;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Gameplay.Random;
using Tetriblox.Gameplay.Commands;
using Tetriblox.LevelValidation.Validation;
using Tetriblox.Puzzle;
using Tetriblox.Puzzle.BoardEntities;
using Tetriblox.Puzzle.Boosters;
using Tetriblox.Puzzle.Bosses;
using Tetriblox.Puzzle.Challenges;
using Tetriblox.Puzzle.Collectibles;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Objectives;
using Tetriblox.Puzzle.Obstacles;
using Tetriblox.Puzzle.Statistics;
using Tetriblox.Puzzle.Triggers;
using Tetriblox.Presentation.Theme;
using Tetriblox.Presentation.Game;

namespace Tetriblox.Tests
{
    /// <summary>
    /// Mock logger that caches logs instead of writing to console.
    /// </summary>
    public class MockLogger : ITetribloxLogger
    {
        public List<string> LoggedLines { get; } = new();
        public void Log(LogSeverity severity, string message, string? context = null) => LoggedLines.Add($"[{severity}] {message}");
        public void LogException(Exception ex, string msg, string? ctx = null) => LoggedLines.Add($"[Exception] {msg}: {ex.Message}");
    }

    /// <summary>
    /// Mock EventBus checking published events.
    /// </summary>
    public class MockEventBus : IEventBus
    {
        public List<IEvent> DispatchedEvents { get; } = new();
        public Dictionary<Type, List<object>> Handlers { get; } = new();

        public void Publish<T>(T eventData) where T : class, IEvent
        {
            DispatchedEvents.Add(eventData);
            if (Handlers.TryGetValue(typeof(T), out var list))
            {
                foreach (var handler in list)
                {
                    ((Action<T>)handler).Invoke(eventData);
                }
            }
        }

        public void Subscribe<T>(Action<T> handler) where T : class, IEvent
        {
            Type t = typeof(T);
            if (!Handlers.TryGetValue(t, out var list))
            {
                list = new List<object>();
                Handlers[t] = list;
            }
            list.Add(handler);
        }

        public void Unsubscribe<T>(Action<T> handler) where T : class, IEvent
        {
            Type t = typeof(T);
            if (Handlers.TryGetValue(t, out var list))
            {
                list.Remove(handler);
            }
        }
    }

    [TestFixture]
    public class BoardTests
    {
        private MockLogger _logger = null!;

        [SetUp]
        public void Setup()
        {
            _logger = new MockLogger();
        }

        [Test]
        public void TestBoardResizingAndInitialization()
        {
            // Verify custom dimensions
            BoardConfiguration config = new()
            {
                Width = 14,
                Height = 26,
                HiddenRows = 4,
                SpawnPosition = new Vector2I(6, 26)
            };

            Board board = new Board(config, _logger);
            
            Assert.AreEqual(14, board.Configuration.Width);
            Assert.AreEqual(26, board.Configuration.Height);
            Assert.AreEqual(30, board.Configuration.TotalHeight); // Total height = height + hidden
            
            // Verify all cells default to empty
            Assert.IsFalse(board.GetCell(new Vector2I(0, 0)).IsOccupied);
            Assert.IsFalse(board.GetCell(new Vector2I(13, 29)).IsOccupied);
        }

        [Test]
        public void TestBoardIsFullyEmptyDetectsEmptyAndOccupiedStates()
        {
            Board board = new Board(BoardConfiguration.Default, _logger);
            Assert.IsTrue(board.IsFullyEmpty(), "A freshly constructed board should be fully empty.");

            board.SetCell(new Vector2I(3, 5), new CellState { IsOccupied = true });
            Assert.IsFalse(board.IsFullyEmpty(), "A board with any occupied visible cell should not be fully empty.");

            board.SetCell(new Vector2I(3, 5), CellState.Empty);
            Assert.IsTrue(board.IsFullyEmpty(), "Clearing the only occupied cell should make the board fully empty again.");
        }

        [Test]
        public void TestGridCollisionChecking()
        {
            Board board = new Board(BoardConfiguration.Default, _logger);

            // Shape: square O-piece local offsets
            Vector2I[] relativeBlocks = { new(0, 0), new(1, 0), new(0, 1), new(1, 1) };

            // Position at (0, 0) is valid
            Assert.IsFalse(board.CheckCollision(relativeBlocks, new Vector2I(0, 0)));

            // Position going out left boundary
            Assert.IsTrue(board.CheckCollision(relativeBlocks, new Vector2I(-1, 0)));

            // Position going out floor boundary
            Assert.IsTrue(board.CheckCollision(relativeBlocks, new Vector2I(0, -1)));

            // Lock a block at (2,0)
            board.SetCell(new Vector2I(2, 0), new CellState { IsOccupied = true });

            // Checking collision overlapping with locked cell
            Assert.IsTrue(board.CheckCollision(relativeBlocks, new Vector2I(2, 0)));
        }

        [Test]
        public void TestLineClearShiftsWithSteelBlockSafety()
        {
            Board board = new Board(new BoardConfiguration { Width = 4, Height = 4, HiddenRows = 2 }, _logger);

            // Fill row 0 with normal blocks
            for (int x = 0; x < 4; x++)
            {
                board.SetCell(new Vector2I(x, 0), new CellState { IsOccupied = true, VisualThemeIndex = 1 });
            }

            // Fill cell (1, 1) with normal block
            board.SetCell(new Vector2I(1, 1), new CellState { IsOccupied = true, VisualThemeIndex = 2 });

            // Run lines checking
            var fullRows = board.GetFullRows();
            Assert.AreEqual(1, fullRows.Count);
            Assert.AreEqual(0, fullRows[0]);

            board.ClearLines(fullRows);

            // Verify row 0 got cleared and row 1 dropped to row 0
            Assert.IsFalse(board.GetCell(new Vector2I(0, 0)).IsOccupied);
            Assert.IsTrue(board.GetCell(new Vector2I(1, 0)).IsOccupied); // Dropped down
            Assert.AreEqual(2, board.GetCell(new Vector2I(1, 0)).VisualThemeIndex);

            // Now test SteelBlock blocking line clear
            // Refill row 0: all occupied, but one is a SteelBlock
            for (int x = 0; x < 4; x++)
            {
                board.SetCell(new Vector2I(x, 0), new CellState 
                { 
                    IsOccupied = true, 
                    ObstacleType = x == 2 ? "SteelBlock" : null 
                });
            }

            // Row should NOT be full due to SteelBlock
            var newFullRows = board.GetFullRows();
            Assert.AreEqual(0, newFullRows.Count);
        }
    }

    [TestFixture]
    public class SRSTests
    {
        [Test]
        public void TestSRSWallKickRotation()
        {
            // Request kicks for T piece rotating from Spawn to Clockwise
            Vector2I[] kicks = SRSData.GetKicks(TetrominoType.T, RotationState.Spawn, RotationState.Clockwise);
            
            // Should contain 5 kick tests
            Assert.AreEqual(5, kicks.Length);
            Assert.AreEqual(new Vector2I(0, 0), kicks[0]);
            Assert.AreEqual(new Vector2I(-1, 0), kicks[1]);
        }
    }

    [TestFixture]
    public class QueueTests
    {
        [Test]
        public void TestBagRandomPieceGeneratorDistribution()
        {
            var rnd = new DeterministicRandomProvider();
            rnd.SetSeed(100);

            var bagProvider = new BagRandomPieceProvider(rnd);

            // Fetch 7 consecutive pieces
            var list = new List<TetrominoType>();
            for (int i = 0; i < 7; i++)
            {
                list.Add(bagProvider.NextPiece());
            }

            // Verify all 7 distinct pieces are present (no duplicates inside the bag)
            Assert.AreEqual(7, new HashSet<TetrominoType>(list).Count);
        }

        [Test]
        public void TestLevelSequencePieceProviderCycles()
        {
            var rnd = new DeterministicRandomProvider();
            var sequence = new List<TetrominoType> { TetrominoType.I, TetrominoType.T };

            var listProvider = new LevelSequencePieceProvider(sequence, new BagRandomPieceProvider(rnd));

            Assert.AreEqual(TetrominoType.I, listProvider.NextPiece());
            Assert.AreEqual(TetrominoType.T, listProvider.NextPiece());
            // Cycles back to beginning
            Assert.AreEqual(TetrominoType.I, listProvider.NextPiece());
        }
    }

    [TestFixture]
    public class ReplayTests
    {
        [Test]
        public void TestDeterministicCommandReplay()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var rnd = new DeterministicRandomProvider();
            
            var engine = new GameEngine(rnd, eventBus, logger);
            
            // Set simple board config
            var config = new BoardConfiguration { Width = 6, Height = 10, HiddenRows = 2, SpawnPosition = new Vector2I(2, 8) };
            var provider = new LevelSequencePieceProvider(new List<TetrominoType> { TetrominoType.O }, new BagRandomPieceProvider(rnd));

            engine.StartGame(config, provider, 555);

            // Active piece should spawn at spawn position
            Assert.AreEqual(TetrominoType.O, engine.ActivePiece!.Type);
            Assert.AreEqual(new Vector2I(2, 8), engine.ActivePiece.Position);

            // Record movements
            var recorder = new Tetriblox.Gameplay.Commands.ReplayRecorder(logger);
            recorder.StartRecording();

            var moveLeft = new MoveLeftCommand();
            var moveRight = new MoveRightCommand();

            engine.ExecuteCommand(moveLeft);
            recorder.Record(moveLeft, 10);

            engine.ExecuteCommand(moveRight);
            recorder.Record(moveRight, 20);

            // Assert position: left then right = net zero position change
            Assert.AreEqual(new Vector2I(2, 8), engine.ActivePiece.Position);

            // Retrieve recording and replay on a clean engine
            var records = recorder.GetRecords();
            Assert.AreEqual(2, records.Count);

            var playbackEngine = new GameEngine(rnd, eventBus, logger);
            playbackEngine.StartGame(config, provider, 555);

            var player = new ReplayPlayer(records, logger);

            // Simulate tick updates
            for (int tick = 0; tick <= 25; tick++)
            {
                player.Update(tick, (record) =>
                {
                    IGameplayCommand cmd = record.CommandType switch
                    {
                        "MoveLeft" => new MoveLeftCommand(),
                        "MoveRight" => new MoveRightCommand(),
                        _ => throw new Exception("Unknown command")
                    };
                    playbackEngine.ExecuteCommand(cmd);
                });
            }

            // Verify final positions match
            Assert.AreEqual(engine.ActivePiece.Position, playbackEngine.ActivePiece!.Position);
            Assert.IsTrue(player.IsFinished);
        }
    }

    [TestFixture]
    public class SaveAndMigrationTests
    {
        [Test]
        public void TestSaveSerializationAndVersionMigration()
        {
            var logger = new MockLogger();
            
            // Simulate old version save data
            PlayerSaveData oldSave = new()
            {
                Version = 1,
                Inventory = new PlayerInventory { Keys = 2 } // Lower than new minimum (5)
            };

            SaveMigrator migrator = new SaveMigrator(logger);
            bool migrated = migrator.Migrate(oldSave);

            Assert.IsTrue(migrated);
            Assert.AreEqual(SaveMigrator.TargetVersion, oldSave.Version);
            Assert.AreEqual(5, oldSave.Inventory.Keys); // Upgraded keys count
        }

        [Test]
        public void TestSaveMigrationV2ToV3PreservesExistingDataAndResetsStaleChallengeDates()
        {
            var logger = new MockLogger();

            PlayerSaveData oldSave = new()
            {
                Version = 2,
                Inventory = new PlayerInventory { Coins = 500 },
                Challenges = new PlayerChallengeState
                {
                    CurrentDailyChallengeId = "stale_from_before_sprint_11",
                    LastDailyChallengeDate = "2020-01-01T00:00:00Z",
                    LastWeeklyChallengeDate = "2020-01-01T00:00:00Z"
                }
            };

            SaveMigrator migrator = new SaveMigrator(logger);
            bool migrated = migrator.Migrate(oldSave);

            Assert.IsTrue(migrated);
            Assert.AreEqual(SaveMigrator.TargetVersion, oldSave.Version);
            Assert.AreEqual(500, oldSave.Inventory.Coins, "Existing unrelated data must survive the migration untouched.");
            Assert.AreEqual(string.Empty, oldSave.Challenges.LastDailyChallengeDate, "Stale pre-Sprint-11 date should be cleared so a fresh challenge rotates in.");
            Assert.AreEqual(string.Empty, oldSave.Challenges.LastWeeklyChallengeDate);
            Assert.AreEqual(-1f, new GameStatistics().FastestLevelCompletionSeconds, "New stat field must default to the unset sentinel.");
        }
    }

    [TestFixture]
    public class LevelAndObjectiveTests
    {
        [Test]
        public void TestLevelLoadingAndObjectiveCompletions()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var board = new Board(BoardConfiguration.Default, logger);

            var manager = new ObjectiveManager(board, eventBus, logger);

            // Set up line clearing objective
            var configs = new List<ObjectiveConfig>
            {
                new() { Type = "ClearLines", TargetValue = 3 }
            };

            manager.LoadObjectives(configs);

            Assert.IsFalse(manager.AreAllObjectivesCompleted());

            // Fire event representing 2 cleared lines
            eventBus.Publish(new LineClearedEvent(new List<int> { 0, 1 }));
            Assert.IsFalse(manager.AreAllObjectivesCompleted());
            Assert.AreEqual(2, manager.ActiveObjectives[0].CurrentValue);

            // Fire event representing 1 more cleared line
            eventBus.Publish(new LineClearedEvent(new List<int> { 2 }));
            Assert.IsTrue(manager.AreAllObjectivesCompleted());
            Assert.AreEqual(3, manager.ActiveObjectives[0].CurrentValue);
        }
    }

    [TestFixture]
    public class UndoAndHintTests
    {
        [Test]
        public void TestEngineUndoRestoreState()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var rnd = new DeterministicRandomProvider();

            var engine = new GameEngine(rnd, eventBus, logger);
            var config = new BoardConfiguration { Width = 6, Height = 10, HiddenRows = 2, SpawnPosition = new Vector2I(2, 8) };
            var provider = new LevelSequencePieceProvider(new List<TetrominoType> { TetrominoType.O, TetrominoType.I }, new BagRandomPieceProvider(rnd));

            engine.StartGame(config, provider, 777);

            Assert.AreEqual(TetrominoType.O, engine.ActivePiece!.Type);

            // Lock the piece
            engine.ExecuteCommand(new HardDropCommand());

            Assert.AreEqual(TetrominoType.I, engine.ActivePiece!.Type);
            // O-piece local blocks are offset (+1,+1)..(+2,+2) from Position, so with
            // SpawnPosition.X=2 and no lateral movement it lands at columns 3-4, not column 2.
            Assert.IsTrue(engine.Board.GetCell(new Vector2I(3, 0)).IsOccupied);

            // Call Undo
            bool undoSuccess = engine.Undo();
            Assert.IsTrue(undoSuccess);

            // Reverted
            Assert.AreEqual(TetrominoType.O, engine.ActivePiece!.Type);
            Assert.IsFalse(engine.Board.GetCell(new Vector2I(3, 0)).IsOccupied);
        }

        [Test]
        public void TestGameEngineTracksComboAcrossConsecutiveLineClearsAndResetsOnAMiss()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var rnd = new DeterministicRandomProvider();
            var engine = new GameEngine(rnd, eventBus, logger);
            var config = BoardConfiguration.Default;
            var provider = new BagRandomPieceProvider(rnd);
            engine.StartGame(config, provider, 99);

            // Wipe every cell first - a multi-row piece (T/L/J/S/Z) leaves debris in the row
            // above its landing row, which would shift down into row 0 after a clear and could
            // block the next piece from reaching row 0 at all. Starting each attempt from a
            // truly empty board keeps the landing-column computation below valid every time.
            void ClearBoard()
            {
                for (int x = 0; x < config.Width; x++)
                    for (int y = 0; y < config.Height; y++)
                        engine.Board.SetCell(new Vector2I(x, y), CellState.Empty);
            }

            // Fill row 0 everywhere except the active piece's own landing columns, then hard-drop -
            // guarantees a real line clear regardless of which piece/rotation the seed produced
            // (same technique already proven in PlayModeVerifier's smoke tests).
            void FillRowAndDrop()
            {
                ClearBoard();
                Vector2I[] blocks = engine.ActivePiece!.GetBoardBlocks();
                int minY = blocks.Min(b => b.Y);
                var landingColumns = new HashSet<int>(blocks.Where(b => b.Y == minY).Select(b => b.X));
                for (int x = 0; x < config.Width; x++)
                {
                    if (landingColumns.Contains(x)) continue;
                    engine.Board.SetCell(new Vector2I(x, 0), new CellState { IsOccupied = true });
                }
                engine.ExecuteCommand(new HardDropCommand());
            }

            FillRowAndDrop();
            var firstClear = (LineClearedEvent)eventBus.DispatchedEvents.Last(e => e is LineClearedEvent);
            Assert.AreEqual(1, firstClear.ComboCount, "First-ever clear should be combo 1.");

            FillRowAndDrop();
            var secondClear = (LineClearedEvent)eventBus.DispatchedEvents.Last(e => e is LineClearedEvent);
            Assert.AreEqual(2, secondClear.ComboCount, "A second consecutive clearing lock should be combo 2 (back-to-back).");

            // A lock onto a fully empty board clears nothing and should break the streak.
            ClearBoard();
            int lineClearedEventsBeforeMiss = eventBus.DispatchedEvents.Count(e => e is LineClearedEvent);
            engine.ExecuteCommand(new HardDropCommand());
            int lineClearedEventsAfterMiss = eventBus.DispatchedEvents.Count(e => e is LineClearedEvent);
            Assert.AreEqual(lineClearedEventsBeforeMiss, lineClearedEventsAfterMiss, "This drop should not have completed any row.");

            FillRowAndDrop();
            var thirdClear = (LineClearedEvent)eventBus.DispatchedEvents.Last(e => e is LineClearedEvent);
            Assert.AreEqual(1, thirdClear.ComboCount, "The streak should have reset to 1, not continued to 3, after the missed lock.");
        }

        [Test]
        public void TestGetHintEvaluation()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var rnd = new DeterministicRandomProvider();

            var engine = new GameEngine(rnd, eventBus, logger);
            var config = new BoardConfiguration { Width = 6, Height = 10, HiddenRows = 2, SpawnPosition = new Vector2I(2, 8) };
            var provider = new LevelSequencePieceProvider(new List<TetrominoType> { TetrominoType.I }, new BagRandomPieceProvider(rnd));

            engine.StartGame(config, provider, 123);

            bool hasHint = engine.GetHint(out int bestX, out RotationState bestRot);
            Assert.IsTrue(hasHint);
            Assert.IsTrue(bestX >= -2 && bestX <= 6);
        }
    }

    [TestFixture]
    public class StarEvaluatorTests
    {
        [Test]
        public void TestEvaluateStarRatings()
        {
            var level = new LevelDefinition
            {
                Id = "test_level",
                Metadata = new LevelMetadata
                {
                    Star1Threshold = 500,
                    Star2Threshold = 1000,
                    Star3Threshold = 1500
                }
            };

            // 3 Stars
            int stars3 = StarEvaluator.Evaluate(level, 1600, 10, 50f, 0, 0);
            Assert.AreEqual(3, stars3);

            // 2 Stars
            int stars2 = StarEvaluator.Evaluate(level, 1100, 15, 60f, 1, 1);
            Assert.AreEqual(2, stars2);

            // 1 Star
            int stars1 = StarEvaluator.Evaluate(level, 400, 30, 200f, 3, 3);
            Assert.AreEqual(1, stars1);
        }
    }

    [TestFixture]
    public class OfflineLevelValidatorTests
    {
        [Test]
        public void TestLevelValidatorReachableSolvability()
        {
            var validator = new Tetriblox.LevelValidation.Validation.LevelValidator();

            string validJson = @"{
                ""Id"": ""level_001"",
                ""Version"": 1,
                ""Metadata"": {
                    ""Name"": ""Stage 1"",
                    ""Star1Threshold"": 500,
                    ""Star2Threshold"": 1000,
                    ""Star3Threshold"": 1500
                },
                ""BoardConfig"": {
                    ""Width"": 10,
                    ""Height"": 20,
                    ""HiddenRows"": 20,
                    ""SpawnPosition"": {""X"": 4, ""Y"": 20}
                },
                ""PieceSequence"": [""I"", ""O""],
                ""InitialBoard"": [
                    {""X"": 3, ""Y"": 0, ""Type"": ""StarBlock"", ""Integrity"": 1}
                ],
                ""Objectives"": [
                    {""Type"": ""CollectStars"", ""TargetValue"": 1, ""TargetItem"": """"}
                ]
            }";

            bool isValid = validator.ValidateLevel(validJson, out string errMsg);
            Assert.IsTrue(isValid, $"Should be valid: {errMsg}");

            string invalidJson = @"{
                ""Id"": ""level_002"",
                ""Version"": 1,
                ""Metadata"": {
                    ""Name"": ""Stage 2"",
                    ""Star1Threshold"": 500,
                    ""Star2Threshold"": 1000,
                    ""Star3Threshold"": 1500
                },
                ""BoardConfig"": {
                    ""Width"": 10,
                    ""Height"": 20,
                    ""HiddenRows"": 20,
                    ""SpawnPosition"": {""X"": 4, ""Y"": 20}
                },
                ""PieceSequence"": [],
                ""InitialBoard"": [],
                ""Objectives"": [
                    {""Type"": ""CollectStars"", ""TargetValue"": 5, ""TargetItem"": """"}
                ]
            }";

            bool isInvalid = validator.ValidateLevel(invalidJson, out string err);
            Assert.IsFalse(isInvalid);
            Assert.IsTrue(err.Contains("exceeds total StarBlocks"));
        }

        [Test]
        public void TestLevelValidatorRejectsClearLinesTargetUnreachableUnderPlacementLimit()
        {
            var validator = new Tetriblox.LevelValidation.Validation.LevelValidator();

            // 10 line clears on a 10-wide board need at least ceil(10*10/4) = 25 placements,
            // no matter how efficiently pieces stack - 11 is mathematically impossible.
            string impossibleJson = @"{
                ""Id"": ""level_003"",
                ""Version"": 1,
                ""Metadata"": {
                    ""Name"": ""Stage 3"",
                    ""Star1Threshold"": 500,
                    ""Star2Threshold"": 1000,
                    ""Star3Threshold"": 1500
                },
                ""BoardConfig"": {
                    ""Width"": 10,
                    ""Height"": 20,
                    ""HiddenRows"": 20,
                    ""SpawnPosition"": {""X"": 4, ""Y"": 20}
                },
                ""PieceSequence"": [],
                ""PlacementLimit"": 11,
                ""InitialBoard"": [],
                ""Objectives"": [
                    {""Type"": ""ClearLines"", ""TargetValue"": 10, ""TargetItem"": """"}
                ]
            }";

            bool isValid = validator.ValidateLevel(impossibleJson, out string err);
            Assert.IsFalse(isValid);
            Assert.IsTrue(err.Contains("Unsolvable"), $"Expected an unsolvable-layout error, got: {err}");

            // Same objective with a feasible placement budget (25) should pass.
            string feasibleJson = impossibleJson.Replace("\"PlacementLimit\": 11", "\"PlacementLimit\": 25");
            bool isValid2 = validator.ValidateLevel(feasibleJson, out string err2);
            Assert.IsTrue(isValid2, $"Should be valid with a feasible placement limit: {err2}");
        }
    }

    [TestFixture]
    public class KeyRegenerationTests
    {
        [Test]
        public void TestKeysAccumulateOverTime()
        {
            var logger = new MockLogger();
            var service = new SaveService(logger);

            service.CurrentSaveData.Inventory.Keys = 5;
            service.CurrentSaveData.Progress.LastKeyRegenTime = DateTime.UtcNow.AddMinutes(-31).ToString("o");

            bool changed = service.UpdateKeyRegeneration();

            Assert.IsTrue(changed);
            Assert.AreEqual(7, service.CurrentSaveData.Inventory.Keys);
        }
    }

    [TestFixture]
    public class Sprint9BoardEntityTests
    {
        [Test]
        public void TestTurnFinishedEventFiresOnPieceLock()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var rnd = new DeterministicRandomProvider();
            var engine = new GameEngine(rnd, eventBus, logger);

            var config = new BoardConfiguration { Width = 6, Height = 10, HiddenRows = 2, SpawnPosition = new Vector2I(2, 8) };
            var provider = new LevelSequencePieceProvider(new List<TetrominoType> { TetrominoType.O }, new BagRandomPieceProvider(rnd));
            engine.StartGame(config, provider, 1);

            engine.ExecuteCommand(new HardDropCommand());

            Assert.IsTrue(eventBus.DispatchedEvents.Exists(e => e is TurnFinishedEvent),
                "GameEngine.LockPiece should publish TurnFinishedEvent once the turn resolves.");
        }

        [Test]
        public void TestObstacleManagerDispatchesIncrementingTurnCount()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var board = new Board(BoardConfiguration.Default, logger);
            var manager = new ObstacleManager(board, eventBus, logger);

            // Conveyor at (2,0) firing every 2nd turn, with a plain block resting on top at (2,1)
            board.SetCell(new Vector2I(2, 0), new CellState { IsOccupied = true, ObstacleType = "ConveyorTile", Direction = "Right", Interval = 2 });
            board.SetCell(new Vector2I(2, 1), new CellState { IsOccupied = true });

            eventBus.Publish(new TurnFinishedEvent()); // turn 1: interval not met, no move
            Assert.IsTrue(board.GetCell(new Vector2I(2, 1)).IsOccupied, "Block should not have moved on turn 1.");

            eventBus.Publish(new TurnFinishedEvent()); // turn 2: interval met, block slides right
            Assert.IsFalse(board.GetCell(new Vector2I(2, 1)).IsOccupied, "Block should have left its resting cell on turn 2.");
            Assert.IsTrue(board.GetCell(new Vector2I(3, 1)).IsOccupied, "Block should have slid one cell right.");
        }

        [Test]
        public void TestIceBlockRowDirectlyClearedFullyEmptiesAndShiftsRowsAboveDown()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var board = new Board(BoardConfiguration.Default, logger);
            var manager = new ObstacleManager(board, eventBus, logger);

            // Row 0: fully occupied, including one IceBlock cell.
            for (int x = 0; x < board.Configuration.Width; x++)
            {
                board.SetCell(new Vector2I(x, 0), x == 2
                    ? new CellState { IsOccupied = true, ObstacleType = "IceBlock", Integrity = 3 }
                    : new CellState { IsOccupied = true });
            }
            // Row 1: a single marked block that should drop into row 0 once it clears.
            board.SetCell(new Vector2I(1, 1), new CellState { IsOccupied = true, VisualThemeIndex = 5 });

            List<int> fullRows = board.GetFullRows();
            Assert.AreEqual(1, fullRows.Count, "Row 0 should be detected full even with an IceBlock cell.");

            // Mirrors GameEngine.LockPiece's real order: PreLineClearedEvent (obstacle hooks) then ClearLines.
            eventBus.Publish(new PreLineClearedEvent(fullRows));
            board.ClearLines(fullRows);

            // The ice column must be gone, not left behind as an orphaned revealed block.
            Assert.IsFalse(board.GetCell(new Vector2I(2, 0)).IsOccupied,
                "IceBlock's cell should fully clear along with the rest of a directly-completed row.");
            // Row 1's block must have shifted down into row 0 - proving the row wasn't left
            // half-empty and un-shifted (the reported bug).
            Assert.IsTrue(board.GetCell(new Vector2I(1, 0)).IsOccupied,
                "Rows above should shift down once the ice row fully clears.");
            Assert.AreEqual(5, board.GetCell(new Vector2I(1, 0)).VisualThemeIndex);
        }

        [Test]
        public void TestConveyorTileMovesRestingBlockInConfiguredDirection()
        {
            var logger = new MockLogger();
            var board = new Board(BoardConfiguration.Default, logger);
            var conveyor = new ConveyorTile();

            board.SetCell(new Vector2I(2, 0), new CellState { IsOccupied = true, ObstacleType = "ConveyorTile", Direction = "Left", Interval = 1 });
            board.SetCell(new Vector2I(2, 1), new CellState { IsOccupied = true });

            CellState conveyorCell = board.GetCell(new Vector2I(2, 0));
            conveyor.OnTurnFinished(board, new Vector2I(2, 0), ref conveyorCell, 1);

            Assert.IsFalse(board.GetCell(new Vector2I(2, 1)).IsOccupied);
            Assert.IsTrue(board.GetCell(new Vector2I(1, 1)).IsOccupied);
        }

        [Test]
        public void TestTntBlockExplodesInRadiusFromItsOwnIntegrityAndChainsIntoOtherTnt()
        {
            var logger = new MockLogger();
            var board = new Board(BoardConfiguration.Default, logger);
            var tnt = new TntBlock();

            // Primary TNT with Integrity 2 -> radius 2 blast
            Vector2I origin = new Vector2I(5, 5);
            board.SetCell(origin, new CellState { IsOccupied = true, ObstacleType = "TntBlock", Integrity = 2 });
            // A plain block just inside the radius-2 blast
            board.SetCell(new Vector2I(6, 5), new CellState { IsOccupied = true });
            // A chained TNT just inside the blast, itself with a neighbor that should also be caught by its own explosion
            board.SetCell(new Vector2I(7, 5), new CellState { IsOccupied = true, ObstacleType = "TntBlock", Integrity = 1 });
            board.SetCell(new Vector2I(8, 5), new CellState { IsOccupied = true });
            // SteelBlock at the edge of the primary blast should survive
            board.SetCell(new Vector2I(5, 7), new CellState { IsOccupied = true, ObstacleType = "SteelBlock" });

            CellState originCell = board.GetCell(origin);
            tnt.OnCleared(board, origin, ref originCell);

            Assert.IsFalse(board.GetCell(origin).IsOccupied, "Origin TNT should be cleared.");
            Assert.IsFalse(board.GetCell(new Vector2I(6, 5)).IsOccupied, "Plain block in radius should be vaporized.");
            Assert.IsFalse(board.GetCell(new Vector2I(7, 5)).IsOccupied, "Chained TNT should have detonated.");
            Assert.IsFalse(board.GetCell(new Vector2I(8, 5)).IsOccupied, "Block caught by the chained TNT's own blast should be vaporized.");
            Assert.IsTrue(board.GetCell(new Vector2I(5, 7)).IsOccupied, "SteelBlock should survive the explosion.");
            Assert.AreEqual("SteelBlock", board.GetCell(new Vector2I(5, 7)).ObstacleType);
        }

        [Test]
        public void TestSwitchTileReportsStateToTriggerSystemViaEventBus()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var board = new Board(BoardConfiguration.Default, logger);
            var obstacleManager = new ObstacleManager(board, eventBus, logger);
            var triggerSystem = new Tetriblox.Puzzle.Triggers.TriggerSystem(board, eventBus, logger);

            board.SetCell(new Vector2I(3, 0), new CellState { IsOccupied = true, ObstacleType = "SwitchTile" });
            board.SetCell(new Vector2I(3, 1), new CellState { IsOccupied = true }); // plain block resting on the switch

            eventBus.Publish(new TurnFinishedEvent());

            Assert.IsTrue(eventBus.DispatchedEvents.Exists(e => e is SwitchActivatedEvent se && se.Position == new Vector2I(3, 0) && se.IsActive),
                "SwitchTile should report an active state when a plain block rests on it.");

            triggerSystem.Dispose();
        }
    }

    [TestFixture]
    public class Sprint10ContentPipelineTests
    {
        private MockLogger _logger = null!;

        [SetUp]
        public void Setup()
        {
            _logger = new MockLogger();
        }

        [Test]
        public void TestWorldMigratorBumpsLegacyVersionToCurrent()
        {
            var migrator = new WorldMigrator(_logger);
            var world = new WorldDefinition { WorldId = "world_test", Version = 0 };

            migrator.Migrate(world);

            Assert.AreEqual(WorldMigrator.CurrentWorldVersion, world.Version);
        }

        [Test]
        public void TestWorldMigratorLeavesCurrentVersionUnchanged()
        {
            var migrator = new WorldMigrator(_logger);
            var world = new WorldDefinition { WorldId = "world_test", Version = WorldMigrator.CurrentWorldVersion };

            migrator.Migrate(world);

            Assert.AreEqual(WorldMigrator.CurrentWorldVersion, world.Version);
        }

        [Test]
        public void TestDifficultyAnalyzerScoresDenserBoardsHigher()
        {
            var sparse = new LevelDefinition
            {
                BoardConfig = new BoardConfiguration { Width = 10, Height = 20, HiddenRows = 20, SpawnPosition = new Vector2I(4, 20) },
                InitialBoard = new List<InitialBlockData> { new() { X = 0, Y = 0, Type = "WoodBlock" } }
            };
            var dense = new LevelDefinition
            {
                BoardConfig = new BoardConfiguration { Width = 10, Height = 20, HiddenRows = 20, SpawnPosition = new Vector2I(4, 20) },
                InitialBoard = new List<InitialBlockData>()
            };
            for (int x = 0; x < 10; x++)
            {
                for (int y = 0; y < 10; y++)
                {
                    dense.InitialBoard.Add(new InitialBlockData { X = x, Y = y, Type = "SteelBlock" });
                }
            }

            var sparseReport = DifficultyAnalyzer.Analyze(sparse);
            var denseReport = DifficultyAnalyzer.Analyze(dense);

            Assert.GreaterOrEqual(denseReport.DifficultyScore, sparseReport.DifficultyScore);
            Assert.GreaterOrEqual(denseReport.DifficultyScore, 1);
            Assert.LessOrEqual(denseReport.DifficultyScore, 10);
        }

        [Test]
        public void TestLevelValidatorRejectsUnpairedPortal()
        {
            var level = new LevelDefinition
            {
                Id = "test_level",
                BoardConfig = BoardConfiguration.Default,
                InitialBoard = new List<InitialBlockData>
                {
                    new() { X = 1, Y = 1, Type = "PortalTile", Group = "A" }
                    // Missing the second PortalTile in group "A"
                }
            };
            string json = JsonUtility.ToJson(level);

            var validator = new LevelValidator();
            bool isValid = validator.ValidateLevel(json, out string message);

            Assert.IsFalse(isValid);
            StringAssert.Contains("Portal group", message);
        }

        [Test]
        public void TestLevelValidatorRejectsDanglingSwitchTrigger()
        {
            var level = new LevelDefinition
            {
                Id = "test_level",
                BoardConfig = BoardConfiguration.Default,
                InitialBoard = new List<InitialBlockData>(),
                Triggers = new List<LevelTriggerConfig>
                {
                    new() { ConditionType = "SwitchActivated", SwitchX = 5, SwitchY = 5, ActionType = "OpenGate" }
                    // No SwitchTile actually placed at (5,5)
                }
            };
            string json = JsonUtility.ToJson(level);

            var validator = new LevelValidator();
            bool isValid = validator.ValidateLevel(json, out string message);

            Assert.IsFalse(isValid);
            StringAssert.Contains("SwitchActivated", message);
        }

        [Test]
        public void TestLevelValidatorRejectsBossWithZeroHp()
        {
            var level = new LevelDefinition
            {
                Id = "test_level",
                BoardConfig = BoardConfiguration.Default,
                InitialBoard = new List<InitialBlockData>(),
                Boss = new BossConfig { BossType = "ForestGuardian", MaxHp = 0 }
            };
            string json = JsonUtility.ToJson(level);

            var validator = new LevelValidator();
            bool isValid = validator.ValidateLevel(json, out string message);

            Assert.IsFalse(isValid);
            StringAssert.Contains("MaxHp", message);
        }

        [Test]
        public void TestLevelValidatorAcceptsWellFormedPortalAndSwitchLevel()
        {
            var level = new LevelDefinition
            {
                Id = "test_level",
                BoardConfig = BoardConfiguration.Default,
                InitialBoard = new List<InitialBlockData>
                {
                    new() { X = 1, Y = 1, Type = "PortalTile", Group = "A" },
                    new() { X = 8, Y = 1, Type = "PortalTile", Group = "A" },
                    new() { X = 4, Y = 0, Type = "SwitchTile" }
                },
                Triggers = new List<LevelTriggerConfig>
                {
                    new() { ConditionType = "SwitchActivated", SwitchX = 4, SwitchY = 0, ActionType = "OpenGate" }
                }
            };
            string json = JsonUtility.ToJson(level);

            var validator = new LevelValidator();
            bool isValid = validator.ValidateLevel(json, out string message);

            Assert.IsTrue(isValid, $"Expected valid, got: {message}");
        }

        [Test]
        public void TestLevelBalancerRecommendsHigherPlacementLimitForHarderLevels()
        {
            var level = new LevelDefinition
            {
                Id = "test_level",
                Metadata = new LevelMetadata { TargetScore = 1000 },
                BoardConfig = BoardConfiguration.Default,
                InitialBoard = new List<InitialBlockData>()
            };

            var recommendation = LevelBalancer.Recommend(level);

            Assert.AreEqual(500, recommendation.RecommendedStar1Threshold);
            Assert.AreEqual(1000, recommendation.RecommendedStar2Threshold);
            Assert.AreEqual(1500, recommendation.RecommendedStar3Threshold);
            Assert.Greater(recommendation.RecommendedPlacementLimit, 0);
        }
    }

    [TestFixture]
    public class Sprint9Phase2CollectiblesAndBossTests
    {
        [SetUp]
        public void Setup()
        {
            CollectibleRegistry.ResetForTests();
        }

        [Test]
        public void TestCollectibleTilePicksUpRestingBlockAndReportsToBoard()
        {
            var logger = new MockLogger();
            var board = new Board(BoardConfiguration.Default, logger);
            var tile = new CollectibleTile();

            board.SetCell(new Vector2I(2, 0), new CellState { IsOccupied = true, ObstacleType = "CollectibleTile", Group = "test_collectible" });
            board.SetCell(new Vector2I(2, 1), new CellState { IsOccupied = true });

            CellState tileCell = board.GetCell(new Vector2I(2, 0));
            tile.OnTurnFinished(board, new Vector2I(2, 0), ref tileCell);

            Assert.Contains("test_collectible", board.PendingCollectiblePickups);
            Assert.IsFalse(board.GetCell(new Vector2I(2, 1)).IsOccupied, "Resting block should be consumed on pickup.");
        }

        [Test]
        public void TestCollectibleManagerGrantsRewardOnPickup()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var saveService = new SaveService(logger);
            saveService.Load();
            var inventoryService = new InventoryService(saveService, logger);
            var rewardService = new RewardService(saveService, inventoryService, eventBus, logger);

            CollectibleRegistry.RegisterForTests(new CollectibleDefinition { Id = "test_coin", RewardType = "Coins", RewardAmount = 25 });
            var manager = new CollectibleManager(eventBus, logger, rewardService);

            int coinsBefore = saveService.CurrentSaveData.Inventory.Coins;
            eventBus.Publish(new CollectiblePickedEvent("test_coin"));

            Assert.AreEqual(coinsBefore + 25, saveService.CurrentSaveData.Inventory.Coins);
            manager.Dispose();
        }

        [Test]
        public void TestCollectItemsObjectiveTracksMatchingPickupsOnly()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var board = new Board(BoardConfiguration.Default, logger);
            var manager = new ObjectiveManager(board, eventBus, logger);

            manager.LoadObjectives(new List<ObjectiveConfig> { new() { Type = "CollectItems", TargetValue = 2, TargetItem = "relic" } });

            eventBus.Publish(new CollectiblePickedEvent("gold_coin")); // Non-matching, should not count
            Assert.IsFalse(manager.AreAllObjectivesCompleted());

            eventBus.Publish(new CollectiblePickedEvent("relic"));
            eventBus.Publish(new CollectiblePickedEvent("relic"));
            Assert.IsTrue(manager.AreAllObjectivesCompleted());
        }

        [Test]
        public void TestBossManagerSpawnsBossCoreAndTracksDamageToDefeat()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var board = new Board(BoardConfiguration.Default, logger);
            var bossManager = new BossManager(board, eventBus, logger);
            bossManager.OnSpawnEntityRequired = (type, pos, data) =>
            {
                board.SetCell(pos, new CellState { IsOccupied = true, ObstacleType = type, Integrity = data.Integrity });
            };

            bossManager.LoadBoss(new BossConfig { BossType = "ForestGuardian", MaxHp = 2, ActionInterval = 3 });

            Assert.IsTrue(bossManager.HasActiveBoss);
            Assert.AreEqual(2, bossManager.Health.MaxHp);
            Assert.AreEqual(2, bossManager.Health.CurrentHp);
            Assert.IsTrue(eventBus.DispatchedEvents.Exists(e => e is BossHpChangedEvent hp && hp.CurrentHp == 2 && hp.MaxHp == 2));

            // Simulate damage the same way ObstacleManager reports it
            eventBus.Publish(new ObstacleDamagedEvent("BossCoreBlock", new Vector2I(4, 19), 1));
            Assert.AreEqual(1, bossManager.Health.CurrentHp);
            Assert.IsFalse(bossManager.Health.IsDefeated);

            eventBus.Publish(new ObstacleDamagedEvent("BossCoreBlock", new Vector2I(4, 19), 0));
            Assert.IsTrue(bossManager.Health.IsDefeated);
            Assert.IsFalse(bossManager.HasActiveBoss);
            Assert.IsTrue(eventBus.DispatchedEvents.Exists(e => e is BossDefeatedEvent defeated && defeated.BossType == "ForestGuardian"));

            bossManager.Dispose();
        }

        [Test]
        public void TestTriggerSystemForwardsBossHpChangedToUpdateBossHp()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var board = new Board(BoardConfiguration.Default, logger);
            var triggerSystem = new Tetriblox.Puzzle.Triggers.TriggerSystem(board, eventBus, logger);

            triggerSystem.LoadTriggers(new List<LevelTriggerConfig>
            {
                new() { ConditionType = "BossHpChanged", ConditionVal = 0, ActionType = "WinGame" }
            }, initialBossHp: 5);

            eventBus.Publish(new BossHpChangedEvent(0, 5));

            Assert.IsTrue(eventBus.DispatchedEvents.Exists(e => e is VictoryEvent),
                "TriggerSystem should react to BossHpChangedEvent via its existing UpdateBossHp/BossHpChanged evaluation.");

            triggerSystem.Dispose();
        }

        [TestCase(typeof(ForestGuardianBoss), "ForestGuardian", "WoodBlock")]
        [TestCase(typeof(IceTitanBoss), "IceTitan", "IceBlock")]
        [TestCase(typeof(VolcanoBoss), "Volcano", "TntBlock")]
        [TestCase(typeof(MachineBoss), "Machine", "SteelBlock")]
        public void TestBossBehaviourSpawnsExpectedTypeOnIntervalOnly(System.Type behaviourType, string expectedBossType, string expectedSpawnType)
        {
            var behaviour = (IBossBehaviour)System.Activator.CreateInstance(behaviourType)!;

            Assert.AreEqual(expectedBossType, behaviour.BossType);
            Assert.IsNull(behaviour.Evaluate(10, 10, turnCount: 1, actionInterval: 3));
            Assert.IsNull(behaviour.Evaluate(10, 10, turnCount: 2, actionInterval: 3));
            Assert.AreEqual(expectedSpawnType, behaviour.Evaluate(10, 10, turnCount: 3, actionInterval: 3));
            Assert.AreEqual(expectedSpawnType, behaviour.Evaluate(10, 10, turnCount: 6, actionInterval: 3));
        }
    }

    [TestFixture]
    public class Sprint11ChallengesAndStatisticsTests
    {
        [Test]
        public void TestDailyChallengeSelectionIsDeterministicByDate()
        {
            var catalog = new List<ChallengeDefinition>
            {
                new() { Id = "a" }, new() { Id = "b" }, new() { Id = "c" }, new() { Id = "d" }
            };
            var date = new DateTime(2026, 3, 15);

            var first = DailyChallengeManager.SelectChallengeForDate(date, catalog);
            var second = DailyChallengeManager.SelectChallengeForDate(date, catalog);

            Assert.AreEqual(first.Id, second.Id, "The same UTC date must always select the same challenge.");
        }

        [Test]
        public void TestWeeklyChallengeSelectionIsDeterministicByWeek()
        {
            var catalog = new List<ChallengeDefinition>
            {
                new() { Id = "a" }, new() { Id = "b" }, new() { Id = "c" }, new() { Id = "d" }
            };
            // GetWeekBucket is a dependency-free "days since Jan 1st, chunked by 7" bucket, not
            // aligned to real Monday-Sunday weeks - pick two dates known to share a bucket.
            var bucketStart = new DateTime(2026, 3, 12); // day-of-year 71 -> bucket (71-1)/7 = 10
            var bucketEnd = new DateTime(2026, 3, 18);   // day-of-year 77 -> bucket (77-1)/7 = 10
            Assert.AreEqual(DateTimeUtility.GetWeekBucket(bucketStart), DateTimeUtility.GetWeekBucket(bucketEnd), "Test setup assumption invalid.");

            var first = WeeklyChallengeManager.SelectChallengeForWeek(bucketStart, catalog);
            var second = WeeklyChallengeManager.SelectChallengeForWeek(bucketEnd, catalog);

            Assert.AreEqual(first.Id, second.Id, "Dates within the same week bucket must select the same challenge.");
        }

        [Test]
        public void TestDailyChallengeManagerRefreshesOncePerCalendarDayNotEveryCall()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var saveService = new SaveService(logger);
            saveService.Load();
            var inventoryService = new InventoryService(saveService, logger);
            var rewardService = new RewardService(saveService, inventoryService, eventBus, logger);

            var manager = new DailyChallengeManager(saveService, rewardService, eventBus, logger, new AnalyticsServiceStub(logger));
            string firstId = saveService.CurrentSaveData.Challenges.CurrentDailyChallengeId;
            Assert.IsNotEmpty(firstId, "A challenge should be selected on first construction.");

            manager.RefreshIfNeeded();
            Assert.AreEqual(firstId, saveService.CurrentSaveData.Challenges.CurrentDailyChallengeId,
                "Calling RefreshIfNeeded again the same day must not rotate to a new challenge.");
        }

        [Test]
        public void TestDailyChallengeManagerTracksClearLinesProgressAndCompletes()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var saveService = new SaveService(logger);
            saveService.Load();
            var inventoryService = new InventoryService(saveService, logger);
            var rewardService = new RewardService(saveService, inventoryService, eventBus, logger);
            var manager = new DailyChallengeManager(saveService, rewardService, eventBus, logger, new AnalyticsServiceStub(logger));

            var challenges = saveService.CurrentSaveData.Challenges;
            challenges.CurrentDailyChallengeId = "test_clear_lines";
            challenges.DailyProgress = 0;
            challenges.DailyCompleted = false;
            challenges.DailyRewardClaimed = false;

            // Directly exercise progress tracking against a known challenge type via the same
            // event the real board-clear pipeline publishes.
            manager.RegisterForTests(new ChallengeDefinition { Id = "test_clear_lines", ChallengeType = "ClearLines", TargetValue = 5, RewardType = "Coins", RewardAmount = 100 });

            eventBus.Publish(new LineClearedEvent(new List<int> { 0, 1, 2 })); // 3 lines
            Assert.IsFalse(challenges.DailyCompleted);

            eventBus.Publish(new LineClearedEvent(new List<int> { 0, 1 })); // +2 lines = 5, target met
            Assert.IsTrue(challenges.DailyCompleted);

            bool claimed = manager.ClaimReward();
            Assert.IsTrue(claimed);
            Assert.IsTrue(challenges.DailyRewardClaimed);
            Assert.IsFalse(manager.ClaimReward(), "Claiming twice should fail.");
        }

        [Test]
        public void TestWeeklyChallengeManagerTracksUseBoostersProgressViaDirectCall()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var saveService = new SaveService(logger);
            saveService.Load();
            var inventoryService = new InventoryService(saveService, logger);
            var rewardService = new RewardService(saveService, inventoryService, eventBus, logger);
            var manager = new WeeklyChallengeManager(saveService, rewardService, eventBus, logger, new AnalyticsServiceStub(logger));

            var challenges = saveService.CurrentSaveData.Challenges;
            challenges.CurrentWeeklyChallengeId = "test_use_boosters";
            challenges.WeeklyProgress = 0;
            challenges.WeeklyCompleted = false;

            manager.RegisterForTests(new ChallengeDefinition { Id = "test_use_boosters", ChallengeType = "UseBoosters", TargetValue = 3, RewardType = "Gems", RewardAmount = 10 });

            // Mirrors GameController.UseBooster()'s direct call.
            manager.UpdateProgress("UseBoosters", 1);
            manager.UpdateProgress("UseBoosters", 1);
            Assert.IsFalse(challenges.WeeklyCompleted);

            manager.UpdateProgress("UseBoosters", 1);
            Assert.IsTrue(challenges.WeeklyCompleted);
        }

        [Test]
        public void TestWeeklyChallengeManagerTracksDestroyObstaclesFromEvent()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var saveService = new SaveService(logger);
            saveService.Load();
            var inventoryService = new InventoryService(saveService, logger);
            var rewardService = new RewardService(saveService, inventoryService, eventBus, logger);
            var manager = new WeeklyChallengeManager(saveService, rewardService, eventBus, logger, new AnalyticsServiceStub(logger));

            var challenges = saveService.CurrentSaveData.Challenges;
            challenges.CurrentWeeklyChallengeId = "test_destroy_ice";
            challenges.WeeklyProgress = 0;
            challenges.WeeklyCompleted = false;

            manager.RegisterForTests(new ChallengeDefinition { Id = "test_destroy_ice", ChallengeType = "DestroyObstacles", TargetValue = 2, TargetItem = "IceBlock", RewardType = "Coins", RewardAmount = 50 });

            eventBus.Publish(new DestroyObstacleObjectiveEvent("WoodBlock")); // non-matching type, ignored
            Assert.AreEqual(0, challenges.WeeklyProgress);

            eventBus.Publish(new DestroyObstacleObjectiveEvent("IceBlock"));
            eventBus.Publish(new DestroyObstacleObjectiveEvent("IceBlock"));
            Assert.IsTrue(challenges.WeeklyCompleted);
        }

        [Test]
        public void TestPlayerStatisticsTrackerTracksFastestCompletionAndPerfectClears()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var saveService = new SaveService(logger);
            saveService.Load();
            var tracker = new PlayerStatisticsTracker(saveService, eventBus, logger);
            var stats = saveService.CurrentSaveData.Statistics;

            // SaveService persists to a real file, so start from a known state rather than
            // assuming a pristine save (matches how DailyChallengeManager's test resets progress
            // fields up front instead of asserting on whatever an earlier test run left behind).
            stats.FastestLevelCompletionSeconds = -1f;
            stats.PerfectClears = 0;

            tracker.ReportLevelCompletion(90f, boardFullyCleared: false);
            Assert.AreEqual(90f, stats.FastestLevelCompletionSeconds);
            Assert.AreEqual(0, stats.PerfectClears);

            tracker.ReportLevelCompletion(45f, boardFullyCleared: true);
            Assert.AreEqual(45f, stats.FastestLevelCompletionSeconds, "A faster completion should replace the recorded best.");
            Assert.AreEqual(1, stats.PerfectClears);

            tracker.ReportLevelCompletion(120f, boardFullyCleared: false);
            Assert.AreEqual(45f, stats.FastestLevelCompletionSeconds, "A slower completion must not overwrite the existing best.");
        }

        [Test]
        public void TestPlayerStatisticsTrackerTracksBossWinsFromEvent()
        {
            var logger = new MockLogger();
            var eventBus = new MockEventBus();
            var saveService = new SaveService(logger);
            saveService.Load();
            var tracker = new PlayerStatisticsTracker(saveService, eventBus, logger);

            int before = saveService.CurrentSaveData.Statistics.BossWins;
            eventBus.Publish(new BossDefeatedEvent("ForestGuardian"));

            Assert.AreEqual(before + 1, saveService.CurrentSaveData.Statistics.BossWins);
        }
    }

    [TestFixture]
    public class Sprint13OnlineServicesTests
    {
        [Test]
        public void TestSaveMigrationV4ToV5GeneratesStableAnonymousPlayerIdAndInitializesNewLists()
        {
            var logger = new MockLogger();

            PlayerSaveData oldSave = new()
            {
                Version = 4,
                Inventory = new PlayerInventory { Coins = 777 },
                // JsonUtility.FromJson leaves object-typed fields null (not their C# initializer)
                // when the source JSON predates the field entirely, so a pre-Sprint-13 save is
                // realistically simulated as null here rather than a fresh default instance.
                Account = null!,
                LeaderboardBests = null!,
                ProcessedPurchaseIds = null!
            };

            SaveMigrator migrator = new SaveMigrator(logger);
            bool migrated = migrator.Migrate(oldSave);

            Assert.IsTrue(migrated);
            Assert.AreEqual(SaveMigrator.TargetVersion, oldSave.Version);
            Assert.AreEqual(777, oldSave.Inventory.Coins, "Existing unrelated data must survive the migration untouched.");
            Assert.IsNotNull(oldSave.Account);
            Assert.IsNotEmpty(oldSave.Account!.PlayerId, "A stable anonymous PlayerId must be generated for pre-Sprint-13 saves.");
            Assert.IsTrue(oldSave.Account.IsAnonymous);
            Assert.IsNotNull(oldSave.LeaderboardBests);
            Assert.IsNotNull(oldSave.ProcessedPurchaseIds);
        }

        [Test]
        public void TestLocalAuthenticationServiceGeneratesAndPersistsStablePlayerId()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            saveService.CurrentSaveData.Account = new PlayerAccount();
            var auth = new LocalAuthenticationService(saveService, logger);

            Assert.IsFalse(auth.IsAuthenticated);

            bool completed = false;
            bool success = false;
            auth.SignInAnonymously(result => { completed = true; success = result; });

            Assert.IsTrue(completed);
            Assert.IsTrue(success);
            Assert.IsTrue(auth.IsAuthenticated);
            string firstId = auth.PlayerId ?? string.Empty;
            Assert.IsNotEmpty(firstId);

            auth.SignInAnonymously(_ => { });
            Assert.AreEqual(firstId, auth.PlayerId, "Re-signing in anonymously must reuse the existing stable PlayerId, not regenerate it.");
        }

        [Test]
        public void TestLocalLeaderboardServiceStoresPersonalBestAndIgnoresLowerScores()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            saveService.CurrentSaveData.LeaderboardBests.Clear();
            var analytics = new AnalyticsServiceStub(logger);
            var leaderboard = new LocalLeaderboardService(saveService, logger, analytics);

            bool submitted = false;
            leaderboard.SubmitScore("world_1_story", 500, ok => submitted = ok);
            Assert.IsTrue(submitted);

            List<LeaderboardEntry>? topScores = null;
            leaderboard.GetTopScores("world_1_story", 10, list => topScores = list);
            Assert.IsNotNull(topScores);
            Assert.AreEqual(1, topScores!.Count);
            Assert.AreEqual(500, topScores[0].Score);

            leaderboard.SubmitScore("world_1_story", 300, _ => { });
            leaderboard.GetTopScores("world_1_story", 10, list => topScores = list);
            Assert.AreEqual(500, topScores![0].Score, "A lower score must not replace an existing personal best.");

            leaderboard.SubmitScore("world_1_story", 900, _ => { });
            leaderboard.GetTopScores("world_1_story", 10, list => topScores = list);
            Assert.AreEqual(900, topScores![0].Score, "A higher score must replace the existing personal best.");
        }

        [Test]
        public void TestLocalRemoteConfigServiceFallsBackForMissingKeysButReadsSeededOnes()
        {
            var logger = new MockLogger();
            var remoteConfig = new LocalRemoteConfigService(logger);

            Assert.AreEqual(42, remoteConfig.GetInt("definitely_not_a_real_key", 42));
            Assert.AreEqual(3.5f, remoteConfig.GetFloat("definitely_not_a_real_key", 3.5f));
            Assert.AreEqual("fallback", remoteConfig.GetString("definitely_not_a_real_key", "fallback"));
            Assert.IsTrue(remoteConfig.GetBool("definitely_not_a_real_key", true));

            // challenge_rotation_enabled is seeded as "true" in Resources/RemoteConfig/remote_config.json -
            // reading it with a false fallback should still return the real seeded value.
            Assert.IsTrue(remoteConfig.GetBool("challenge_rotation_enabled", false));
        }

        [Test]
        public void TestPurchaseServiceStubRejectsDuplicateTransactionReplay()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            saveService.CurrentSaveData.ProcessedPurchaseIds.Clear();
            var analytics = new AnalyticsServiceStub(logger);
            var purchaseService = new PurchaseServiceStub(logger, saveService, analytics);

            string txnId = Guid.NewGuid().ToString("N");
            bool firstResult = false;
            purchaseService.PurchaseProduct("gems_small", txnId, ok => firstResult = ok);
            Assert.IsTrue(firstResult);
            Assert.IsTrue(purchaseService.IsTransactionProcessed(txnId));

            bool secondResult = true;
            purchaseService.PurchaseProduct("gems_small", txnId, ok => secondResult = ok);
            Assert.IsFalse(secondResult, "A replayed transaction id must be rejected, not granted a second time.");
        }

        [Test]
        public void TestSaveChecksumDetectsTamperingAndFallsBackToDefaults()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            try
            {
                saveService.CurrentSaveData.Inventory.Coins = 12345;
                saveService.Save();

                string savePath = System.IO.Path.Combine(Application.persistentDataPath, "player_progress.json");
                string tamperedJson = System.IO.File.ReadAllText(savePath).Replace("12345", "987654321");
                System.IO.File.WriteAllText(savePath, tamperedJson);

                var reloaded = new SaveService(logger);
                reloaded.Load();

                Assert.AreNotEqual(987654321, reloaded.CurrentSaveData.Inventory.Coins, "A tampered save (mismatched checksum) must not have its modified value trusted.");
                Assert.AreEqual(100, reloaded.CurrentSaveData.Inventory.Coins, "Tamper detection should fall back to a fresh default save (default Coins = 100).");
            }
            finally
            {
                // Restore a clean on-disk save so later tests reading the same shared file aren't affected.
                saveService.DeleteSave();
            }
        }

        [Test]
        public void TestLocalCloudSaveServiceSyncUpAndSyncDownRoundTripThroughRealSaveService()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            try
            {
                saveService.Load();
                saveService.CurrentSaveData.Inventory.Coins = 4242;
                var cloudSave = new LocalCloudSaveService(saveService, logger);

                bool syncUpResult = false;
                cloudSave.SyncUp(success => syncUpResult = success);

                Assert.IsTrue(syncUpResult, "SyncUp should succeed when not simulating offline mode.");
                Assert.IsNotNull(cloudSave.LastSyncTime, "SyncUp must stamp LastSyncTime on success.");
                Assert.AreEqual(cloudSave.LastSyncTime!.Value.ToString("o"), saveService.CurrentSaveData.Account.LastSyncTime,
                    "The stamped LastSyncTime must also be persisted onto PlayerAccount.");

                // Mutate in-memory state without saving, then SyncDown should reload the last-saved value from disk.
                saveService.CurrentSaveData.Inventory.Coins = 999;
                bool syncDownResult = false;
                cloudSave.SyncDown(success => syncDownResult = success);

                Assert.IsTrue(syncDownResult, "SyncDown should succeed when not simulating offline mode.");
                Assert.AreEqual(4242, saveService.CurrentSaveData.Inventory.Coins,
                    "SyncDown must reload the previously-synced (saved) value, discarding the un-persisted in-memory mutation.");
            }
            finally
            {
                saveService.DeleteSave();
            }
        }

        [Test]
        public void TestLocalCloudSaveServiceHonorsForceOfflineSimulation()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            try
            {
                saveService.Load();
                var cloudSave = new LocalCloudSaveService(saveService, logger);

                NetworkSimulationState.ForceOffline = true;
                bool? syncUpResult = null;
                cloudSave.SyncUp(success => syncUpResult = success);

                Assert.AreEqual(false, syncUpResult, "SyncUp must report failure while offline mode is simulated.");
                Assert.IsNull(cloudSave.LastSyncTime, "LastSyncTime must not be stamped when the sync was skipped for simulated offline mode.");

                bool? syncDownResult = null;
                cloudSave.SyncDown(success => syncDownResult = success);
                Assert.AreEqual(false, syncDownResult, "SyncDown must also report failure while offline mode is simulated.");
            }
            finally
            {
                // Static admin toggle - must reset regardless of outcome so it doesn't leak into other tests.
                NetworkSimulationState.ForceOffline = false;
                saveService.DeleteSave();
            }
        }
    }

    [TestFixture]
    public class Sprint14PerformanceTests
    {
        [Test]
        public void TestSaveServiceBatchesMultipleSavesIntoOneDiskWrite()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            try
            {
                saveService.BeginBatch();
                saveService.CurrentSaveData.Inventory.Coins = 100;
                saveService.Save();
                saveService.CurrentSaveData.Inventory.Gems = 5;
                saveService.Save();
                saveService.CurrentSaveData.Statistics.TotalLevelsWon = 1;
                saveService.Save();
                Assert.AreEqual(0, saveService.DiskWriteCount, "No disk write should happen until the outermost EndBatch().");
                saveService.EndBatch();

                Assert.AreEqual(1, saveService.DiskWriteCount, "A batched sequence of 3 Save() calls must collapse into exactly 1 disk write.");

                // Reload from disk and confirm the FINAL accumulated state was actually persisted,
                // not just an early/partial snapshot.
                var reloaded = new SaveService(logger);
                reloaded.Load();
                Assert.AreEqual(100, reloaded.CurrentSaveData.Inventory.Coins);
                Assert.AreEqual(5, reloaded.CurrentSaveData.Inventory.Gems);
                Assert.AreEqual(1, reloaded.CurrentSaveData.Statistics.TotalLevelsWon);
            }
            finally
            {
                saveService.DeleteSave();
            }
        }

        [Test]
        public void TestSaveServiceWithoutBatchWritesImmediatelyEveryTime()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            try
            {
                saveService.Save();
                saveService.Save();
                saveService.Save();
                Assert.AreEqual(3, saveService.DiskWriteCount, "Calls outside a batch scope must continue to write immediately, exactly as before batching was introduced.");
            }
            finally
            {
                saveService.DeleteSave();
            }
        }

        [Test]
        public void TestSaveServiceNestedBatchesOnlyWriteOnOutermostEndBatch()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            try
            {
                saveService.BeginBatch();
                saveService.BeginBatch(); // nested
                saveService.CurrentSaveData.Inventory.Coins = 42;
                saveService.Save();
                saveService.EndBatch(); // inner end - must not write yet
                Assert.AreEqual(0, saveService.DiskWriteCount, "A nested EndBatch() must not write while an outer batch scope is still open.");
                saveService.EndBatch(); // outer end - now it writes
                Assert.AreEqual(1, saveService.DiskWriteCount);
            }
            finally
            {
                saveService.DeleteSave();
            }
        }

        [Test]
        public void TestAssetManagerCachesRepeatedLoadsOfTheSameKey()
        {
            var logger = new MockLogger();
            var assetManager = new AssetManager(logger);

            Sprite? first = null;
            Sprite? second = null;
            assetManager.LoadSprite("definitely_not_a_real_sprite_key", s => first = s);
            assetManager.LoadSprite("definitely_not_a_real_sprite_key", s => second = s);

            Assert.AreEqual(1, assetManager.CacheMissCount, "The second load of the same key must be served from cache, not hit Resources.Load again.");
            Assert.IsNotNull(first);
            Assert.AreSame(first, second, "Cached loads must return the exact same Sprite instance.");
        }

        [Test]
        public void TestReplayRecorderSerializesWithoutPrettyPrintAndRemainsRoundTrippable()
        {
            var logger = new MockLogger();
            var recorder = new Tetriblox.Gameplay.ReplayRecorder(logger);
            recorder.StartRecording("smoke_test_level", 123);
            recorder.RecordCommand("MoveLeft", 1, 0);
            recorder.RecordCommand("HardDrop", 0, 0);
            recorder.StopRecording();

            string json = recorder.SerializeReplay();

            Assert.IsFalse(json.Contains("\n    "), "Pretty-print must be disabled - no indented newlines expected in compact JSON output.");

            Tetriblox.Gameplay.ReplayRecord? parsed = JsonUtility.FromJson<Tetriblox.Gameplay.ReplayRecord>(json);
            Assert.IsNotNull(parsed);
            Assert.AreEqual("smoke_test_level", parsed!.LevelId);
            Assert.AreEqual(123, parsed.RandomSeed);
            Assert.AreEqual(2, parsed.Inputs.Count);
            Assert.AreEqual("MoveLeft", parsed.Inputs[0].CommandType);
        }

        [Test]
        public void TestDeviceProfileClassifiesTiersFromRawSystemInfoValues()
        {
            Assert.AreEqual(DeviceTier.Low, DeviceProfile.Classify(systemMemoryMb: 2048, processorCount: 4, graphicsMemoryMb: 256),
                "Low RAM/core-count/VRAM should classify as Low regardless of the other two values.");
            Assert.AreEqual(DeviceTier.Medium, DeviceProfile.Classify(systemMemoryMb: 4096, processorCount: 6, graphicsMemoryMb: 1024),
                "Mid-range values on all three axes should classify as Medium.");
            Assert.AreEqual(DeviceTier.High, DeviceProfile.Classify(systemMemoryMb: 8192, processorCount: 8, graphicsMemoryMb: 4096),
                "High RAM/core-count/VRAM on all three axes should classify as High.");
        }

        [Test]
        public void TestQualityManagerApplyDrivesTheSharedAccessibilityGates()
        {
            QualityManager.Apply(QualityPreset.Low);
            Assert.IsTrue(Tetriblox.Presentation.Animations.UIAnimation.ReducedMotion);
            Assert.IsTrue(ParticleManager.ReducedParticles);
            Assert.AreEqual(QualityPreset.Low, QualityManager.CurrentPreset);

            QualityManager.Apply(QualityPreset.Ultra);
            Assert.IsFalse(Tetriblox.Presentation.Animations.UIAnimation.ReducedMotion);
            Assert.IsFalse(ParticleManager.ReducedParticles);
            Assert.AreEqual(QualityPreset.Ultra, QualityManager.CurrentPreset);
        }

        [Test]
        public void TestCrashReporterWritesEntryOnExceptionTypeLogMessage()
        {
            CrashReporter.Initialize();
            try
            {
                string beforeContent = System.IO.File.Exists(CrashReporter.LogFilePath)
                    ? System.IO.File.ReadAllText(CrashReporter.LogFilePath)
                    : string.Empty;

                CrashReporter.SimulateLogMessageForTests("Sprint14 test exception", "at TestStack.Method()", LogType.Exception);

                Assert.IsTrue(System.IO.File.Exists(CrashReporter.LogFilePath));
                string afterContent = System.IO.File.ReadAllText(CrashReporter.LogFilePath);
                Assert.Greater(afterContent.Length, beforeContent.Length, "A new crash entry must have been appended.");
                Assert.IsTrue(afterContent.Contains("Sprint14 test exception"));
                Assert.IsTrue(afterContent.Contains("CRASH REPORT"));
            }
            finally
            {
                if (System.IO.File.Exists(CrashReporter.LogFilePath)) System.IO.File.Delete(CrashReporter.LogFilePath);
            }
        }

        [Test]
        public void TestSafeAreaControllerWrapExistingChildrenPreservesOriginalSiblingOrder()
        {
            GameObject canvasObj = new GameObject("TestCanvas", typeof(RectTransform));
            try
            {
                GameObject childA = new GameObject("A", typeof(RectTransform));
                childA.transform.SetParent(canvasObj.transform, false);
                GameObject childB = new GameObject("B", typeof(RectTransform));
                childB.transform.SetParent(canvasObj.transform, false);
                GameObject childC = new GameObject("C", typeof(RectTransform));
                childC.transform.SetParent(canvasObj.transform, false);

                Transform safeArea = SafeAreaController.WrapExistingChildren(canvasObj.transform);

                Assert.AreEqual(3, safeArea.childCount);
                Assert.AreEqual("A", safeArea.GetChild(0).name, "Original build order (e.g. background layer built first) must be preserved - reversing it would render the background on top of everything else.");
                Assert.AreEqual("B", safeArea.GetChild(1).name);
                Assert.AreEqual("C", safeArea.GetChild(2).name);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasObj);
            }
        }

        [Test]
        public void TestCrashReporterIgnoresNonExceptionNonErrorLogTypes()
        {
            CrashReporter.Initialize();
            try
            {
                if (System.IO.File.Exists(CrashReporter.LogFilePath)) System.IO.File.Delete(CrashReporter.LogFilePath);

                CrashReporter.SimulateLogMessageForTests("just an info log", "", LogType.Log);
                CrashReporter.SimulateLogMessageForTests("just a warning", "", LogType.Warning);

                Assert.IsFalse(System.IO.File.Exists(CrashReporter.LogFilePath), "Log/Warning severity must not create a crash entry.");
            }
            finally
            {
                if (System.IO.File.Exists(CrashReporter.LogFilePath)) System.IO.File.Delete(CrashReporter.LogFilePath);
            }
        }
    }

    [TestFixture]
    public class Sprint15PolishTests
    {
        [Test]
        public void TestSaveMigrationV5ToV6RetroactivelyMarksExistingPlayersAsHavingSeenTutorial()
        {
            var logger = new MockLogger();
            SaveMigrator migrator = new SaveMigrator(logger);

            PlayerSaveData oldSaveWithProgress = new()
            {
                Version = 5,
                Progress = new PlayerProgress { MaxUnlockedLevel = 10 }
            };
            migrator.Migrate(oldSaveWithProgress);
            Assert.IsTrue(oldSaveWithProgress.Progress.HasSeenTutorial, "A save with real progress migrating from v5 must not be shown the tutorial as if it were brand new.");

            PlayerSaveData freshSave = new()
            {
                Version = 5,
                Progress = new PlayerProgress { MaxUnlockedLevel = 1 }
            };
            migrator.Migrate(freshSave);
            Assert.IsFalse(freshSave.Progress.HasSeenTutorial, "A genuinely fresh save (no progress at all) should still see the tutorial.");
        }

        [Test]
        public void TestTutorialPresenterDoesNotShowWhenAlreadySeen()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            try
            {
                saveService.CurrentSaveData.Progress.HasSeenTutorial = true;

                GameObject parent = new GameObject("TestParent", typeof(RectTransform));
                try
                {
                    Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    TutorialPresenter.ShowIfFirstTime(parent.transform, saveService, font, font);

                    Assert.AreEqual(0, parent.transform.childCount, "ShowIfFirstTime must not build any overlay when HasSeenTutorial is already true - tutorials show only once.");
                }
                finally
                {
                    UnityEngine.Object.DestroyImmediate(parent);
                }
            }
            finally
            {
                saveService.DeleteSave();
            }
        }

        [Test]
        public void TestAccessibilitySettingsPersistThroughSaveAndLoad()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            try
            {
                var settings = saveService.CurrentSaveData.Settings;
                settings.ReducedMotion = true;
                settings.ReducedParticles = true;
                settings.LargeTextMode = true;
                settings.HighContrastMode = true;
                settings.ColorBlindMode = "Protanopia";
                saveService.Save();

                var reloaded = new SaveService(logger);
                reloaded.Load();

                Assert.IsTrue(reloaded.CurrentSaveData.Settings.ReducedMotion);
                Assert.IsTrue(reloaded.CurrentSaveData.Settings.ReducedParticles);
                Assert.IsTrue(reloaded.CurrentSaveData.Settings.LargeTextMode);
                Assert.IsTrue(reloaded.CurrentSaveData.Settings.HighContrastMode);
                Assert.AreEqual("Protanopia", reloaded.CurrentSaveData.Settings.ColorBlindMode);
            }
            finally
            {
                saveService.DeleteSave();
            }
        }

        [Test]
        public void TestSaveServiceRecoversFromBackupOnCorruptionInsteadOfResettingToDefault()
        {
            var logger = new MockLogger();
            var saveService = new SaveService(logger);
            try
            {
                // First valid save - becomes eligible to be backed up on the NEXT write.
                saveService.CurrentSaveData.Inventory.Coins = 500;
                saveService.Save();

                // Second valid save - this write backs up the FIRST save's content (Coins=500)
                // before overwriting the main file with the new content (Coins=999).
                saveService.CurrentSaveData.Inventory.Coins = 999;
                saveService.Save();

                // Corrupt the MAIN save file only (simulating disk corruption / interrupted write) -
                // the checksum sidecar is left pointing at the pre-tamper content, so it mismatches.
                string savePath = System.IO.Path.Combine(Application.persistentDataPath, "player_progress.json");
                string tamperedJson = System.IO.File.ReadAllText(savePath).Replace("999", "123456789");
                System.IO.File.WriteAllText(savePath, tamperedJson);

                var reloaded = new SaveService(logger);
                reloaded.Load();

                Assert.AreEqual(500, reloaded.CurrentSaveData.Inventory.Coins,
                    "Corruption should recover from the last known-good backup (Coins=500), not reset to a fresh default save (which would be Coins=100).");
            }
            finally
            {
                saveService.DeleteSave();
            }
        }

        [Test]
        public void TestJsonLocalizationServiceFallsBackToRawKeyWhenTranslationMissing()
        {
            var logger = new MockLogger();
            var loc = new JsonLocalizationService(logger);

            string missing = loc.GetString("definitely.not.a.real.key");
            Assert.AreEqual("definitely.not.a.real.key", missing, "A missing key must fall back to the raw key itself, never a blank/broken label.");

            string tutorialSkip = loc.GetString("tutorial.skip");
            Assert.AreEqual("Skip", tutorialSkip, "A key that IS seeded in en.json should resolve to its real translated value.");
        }

        [Test]
        public void TestJsonLocalizationServiceSwitchesLanguageAndFallsBackToEnglishForMissingFile()
        {
            var logger = new MockLogger();
            var loc = new JsonLocalizationService(logger);

            loc.SetLanguage("es");
            Assert.AreEqual("es", loc.CurrentLanguage);
            Assert.AreEqual("Omitir", loc.GetString("tutorial.skip"));

            loc.SetLanguage("xx-not-a-real-language");
            Assert.AreEqual("en", loc.CurrentLanguage, "A language with no JSON file must fall back to English rather than breaking.");
            Assert.AreEqual("Skip", loc.GetString("tutorial.skip"));
        }

        [Test]
        public void TestReleaseValidatorReportsNoErrorsInCurrentProject()
        {
            (List<string> errors, List<string> warnings) = Tetriblox.Editor.ReleaseValidator.Validate();
            Assert.AreEqual(0, errors.Count, "ReleaseValidator should report zero errors in a healthy project: " + string.Join("; ", errors));
        }
    }
}
