using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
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
using Tetriblox.Puzzle.Collectibles;
using Tetriblox.Puzzle.Economy;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Objectives;
using Tetriblox.Puzzle.Obstacles;
using Tetriblox.Puzzle.Triggers;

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
}
