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
using Tetriblox.Puzzle;
using Tetriblox.Puzzle.Levels;
using Tetriblox.Puzzle.Objectives;
using Tetriblox.Puzzle.Obstacles;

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
            var recorder = new ReplayRecorder(logger);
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
}
