# Tetriblox: Architecture & Developer Manual

This document details the architectural boundaries, subsystems, and APIs implemented in **Sprint 1** for **Tetriblox**.

---

## 🏗️ 1. Decoupled Assemblies Map

Dependencies flow strictly downward. Core simulations have no references to the Unity API layer, which acts as a presentation facade.

*   `Tetriblox.Infrastructure`: Central logging (`ITetribloxLogger`), event bus routing (`IEventBus`), and application state transitions (`IGameStateMachine`).
*   `Tetriblox.Services`: File save management (`ISaveService`), localization, and stubs for audio/haptics/analytics.
*   `Tetriblox.Gameplay`: Decoupled physics simulation, resizable grid (`Board`), coordinates (`Vector2I`), deterministic PRNG (`IRandomProvider`), SRS kicks, commands (`IGameplayCommand`), and replay systems.
*   `Tetriblox.Puzzle`: Game objective controllers (`ObjectiveManager`), level definitions, obstacle behaviors, and victory loops.
*   `Tetriblox.Presentation`: Monobehaviors (`Bootstrapper`, `GameController`, `InputHandler`, `PoolManager`, `ThemeManager`).

---

## 🎮 2. Input Command Pattern & Replay

All user commands are objects implementing `IGameplayCommand`.

### Event Loop Execution Flow

```
User Input ➔ InputHandler ➔ DispatchCommand(cmd) ➔ GameController
                                                        │
    ┌───────────────────────────────────────────────────┘
    ▼
GameEngine.ExecuteCommand(cmd)
    │
    ├─► Validates collisions & SRS kicks
    ├─► Mutates grid cells
    ├─► Dispatches Events (e.g. PieceMovedEvent)
    │
    ▼
ReplayRecorder.Record(cmd, activeTick)
```

By recording these `CommandRecord`s along with seed numbers, matches can be reproduced with 100% precision.

---

## 🪵 3. Centralized Logging & Error Handling

Use `ITetribloxLogger` resolved from the `DIContainer` instead of raw `Debug.Log` statements.

```csharp
public class SampleSystem
{
    private readonly ITetribloxLogger _logger;
    public SampleSystem(ITetribloxLogger logger) => _logger = logger;

    public void Process()
    {
        _logger.Log(LogSeverity.Info, "Processing transaction", "SHOP");
    }
}
```

*   `DevelopmentLogger`: Writes formatted tag strings to the Unity Console.
*   `ReleaseLogger`: Ignores Verbose/Info traces to avoid GC allocations, printing only errors.
*   `FileLogger`: Appends session entries to a local debug log file under `persistentDataPath`.

---

## 💾 4. Versioning & Migration

To future-proof updates without breaking player progress, Save files and Level configurations contain an integer `version` field. 

When a save file is read, `SaveMigrator` compares version numbers and executes sequential migration transformations (e.g. modifying property structures) to bring the file up-to-date.

---

## 🧪 5. Extensible Obstacles & Objectives

All custom blocks subclass the `Obstacle` class:

```csharp
public abstract class Obstacle
{
    public abstract string TypeName { get; }
    public virtual void OnCleared(Board board, Vector2I position, ref CellState cell);
    public virtual void OnLineClearedAdjacent(Board board, Vector2I position, ref CellState cell);
}
```

These are registered inside `ObstacleRegistry` and automatically resolve when line clears trigger damage sweeps.

Similarly, level goals inherit `Objective` (e.g. `ClearLinesObjective`, `DestroyObstacleObjective`). The `ObjectiveManager` tracks active goal nodes and triggers victory states when all goal criteria evaluate as completed.

---

## ⚙️ 6. System Verification

NUnit tests are located under the `Tetriblox.Tests` assembly in `Assets/_Project/Scripts/Tests/UnitTests.cs`.
They cover:
1. Resizable board allocation and cell validation.
2. Grid boundary collision checking and steel block clear protections.
3. Seeded Fisher-Yates piece bag distribution and predefined sequencing.
4. Deterministic replay timeline execution.
5. Save serialization and version scheme migrations.
6. Objective progress increments.
