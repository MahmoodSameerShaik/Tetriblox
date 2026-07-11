# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Tetriblox is a Unity 6 (6000.0.0f1) puzzle game combining Tetris-style falling-block mechanics with level-based puzzle objectives (blockers, obstacles, boosters, world maps, economy/rewards). All gameplay logic is written as plain C# (no MonoBehaviour dependency) so it can be unit tested outside the Unity player; a thin Presentation layer wires that logic to Unity scenes/UI.

## Commands

This is a Unity project — there is no npm/cargo/make build. Common workflows:

- **Open in Editor**: Open the project root in Unity Hub with Editor version `6000.0.0f1`.
- **Run tests**: Use Unity's Test Runner window (`Window > General > Test Runner`) and run the `EditMode` suite — tests live in the `Tetriblox.Tests` assembly and only compile when `UNITY_INCLUDE_TESTS` is defined (this is Unity's default for the Test Runner).
- **Run tests headless (CI/batch mode)**:
  ```
  /Applications/Unity/Hub/Editor/6000.0.0f1/Unity.app/Contents/MacOS/Unity \
    -batchmode -projectPath "$(pwd)" -runTests -testPlatform EditMode \
    -testResults results.xml -quit
  ```
  Only one Unity instance (Editor or batch) can hold the project at a time — close the Editor before running batch-mode commands, or they fail with "another Unity instance is running".
- **Scene generation**: `Tetriblox.Editor.SceneGenerator` ([SceneGenerator.cs](Assets/_Project/Scripts/Presentation/Editor/SceneGenerator.cs)) auto-regenerates `Bootstrap`, `Splash`, `MainMenu`, `WorldMap`, and `Gameplay` scenes under `Assets/_Project/Scenes/` whenever they're missing, via an `[InitializeOnLoad]` hook that fires on editor load/recompile. It can also be invoked headless via `-executeMethod Tetriblox.Editor.SceneGenerator.GenerateScenes`. Don't hand-edit these generated scenes' GameObject wiring — change the generator instead if the scene structure needs to differ.

## Architecture

### Assembly boundaries (strict, one-directional dependency graph)

Each folder under `Assets/_Project/Scripts/` is its own asmdef; dependencies only flow downward:

```
Tetriblox.Infrastructure   (no deps — logging, events, DI, state machine, common types)
        ↑
Tetriblox.Services         (save, audio/haptics/analytics/ads/purchase stubs)
        ↑
Tetriblox.Gameplay         (board/piece simulation — Unity-independent)
        ↑
Tetriblox.Puzzle           (objectives, obstacles, boosters, economy, levels)
        ↑
Tetriblox.LevelValidation  (JSON level schema validation)
        ↑
Tetriblox.Presentation     (MonoBehaviours, UI, scenes — the only Unity-facing layer)
        ↑
Tetriblox.Tests            (EditMode NUnit tests, references everything)
```

`Tetriblox.Gameplay` and `Tetriblox.Puzzle` contain the entire simulation and are plain C# — no `UnityEngine` references except where unavoidable — which is what makes them independently unit-testable and deterministic (see Replay below). All Unity `MonoBehaviour`s live in `Tetriblox.Presentation`.

### Composition root: `Bootstrapper`

[Bootstrapper.cs](Assets/_Project/Scripts/Presentation/Game/Bootstrapper.cs) is the single entry point (`[DefaultExecutionOrder(-100)]`, `DontDestroyOnLoad`). On `Awake()` it builds a `DIContainer`, registers every service/manager/engine, loads the save file, and wires the `GameStateMachine` states (`Boot → Splash → Loading → MainMenu/WorldMap → Gameplay → Pause/Victory/Rewards/Settings/Store`) before transitioning to `BootState`. When adding a new manager/service, register it here rather than having consumers `new` it up directly.

### DI Container

[DIContainer.cs](Assets/_Project/Scripts/Infrastructure/DI/DIContainer.cs) is a small custom reflection-based container (interface→implementation bindings + instance registration + constructor auto-wiring, picking the constructor with the most parameters). Everything resolved through it is cached as a singleton. There's no scoping — one container instance lives for the app's lifetime, owned by `Bootstrapper`.

### Event-driven core loop

Systems communicate via `IEventBus` ([EventBus.cs](Assets/_Project/Scripts/Infrastructure/Events/EventBus.cs), a synchronous typed pub/sub with exception isolation per-handler) rather than direct references, using event records defined in [GameplayEvents.cs](Assets/_Project/Scripts/Infrastructure/Events/GameplayEvents.cs). Flow for a player action:

```
InputHandler → IGameplayCommand → GameEngine.ExecuteCommand()
                                       │
                    ├─ validates collision / SRS rotation kicks (Board, SRSData)
                    ├─ mutates Board cells
                    ├─ publishes events (PieceMovedEvent, PieceLockedEvent, LineClearedEvent, ...)
                    ▼
                  ReplayRecorder.Record(cmd, tick)
```

`GameEngine` ([GameEngine.cs](Assets/_Project/Scripts/Gameplay/GameEngine.cs)) owns the falling-piece simulation (gravity, lock delay, hold, undo history stack, hard-drop, a simple heuristic hint/AI solver). `PuzzleEngine` ([PuzzleEngine.cs](Assets/_Project/Scripts/Puzzle/PuzzleEngine.cs)) wraps a `GameEngine` and adds `ObjectiveManager`, `ObstacleManager`, and victory/failure handling — it's the level-aware orchestrator that `GameController` (Presentation) drives.

Recording `(command, tick)` pairs plus the RNG seed via `ReplayRecorder`/`IRandomProvider` (`DeterministicRandomProvider`) makes matches fully reproducible — don't introduce non-deterministic logic (wall-clock time, `UnityEngine.Random`, unseeded RNG) into `Gameplay`/`Puzzle` code, since it breaks replay and the undo/history stack.

### Game state machine

`GameStateMachine` ([GameStateMachine.cs](Assets/_Project/Scripts/Infrastructure/State/GameStateMachine.cs)) is a simple registered-states machine (`Enter`/`Exit` lifecycle) distinct from the gameplay simulation state — it governs app-level screens (menu/world map/gameplay/pause/etc.), registered once in `Bootstrapper`.

### Extensibility points

- **Obstacles**: subclass `Obstacle` (`TypeName`, `OnCleared`, `OnLineClearedAdjacent`) and register in `ObstacleRegistry` — see [Obstacle.cs](Assets/_Project/Scripts/Puzzle/Obstacles/Obstacle.cs) / [ObstacleTypes.cs](Assets/_Project/Scripts/Puzzle/Obstacles/ObstacleTypes.cs).
- **Objectives**: subclass the `Objective` base (e.g. `ClearLinesObjective`, `DestroyObstacleObjective`) tracked by `ObjectiveManager` — see [Objectives.cs](Assets/_Project/Scripts/Puzzle/Objectives/Objectives.cs).
- **Levels/Worlds**: JSON-driven, parsed by `LevelParser`/`LevelLoader`/`WorldLoader` into `LevelDefinition`/`WorldDefinition` ([LevelDefinition.cs](Assets/_Project/Scripts/Puzzle/Levels/LevelDefinition.cs)); structural correctness is checked by `Tetriblox.LevelValidation`'s `ILevelValidator` before a level is playable. Level JSON assets ship under `Assets/Resources/Levels/` and `Assets/_Project/Resources/Levels/` (per-world subfolders).

### Save/versioning

`ISaveService`/`SaveService` persist a serializable save model ([SaveModels.cs](Assets/_Project/Scripts/Services/Save/SaveModels.cs)); `SaveMigrator` runs sequential transformations keyed off an integer `Version` field on both save data and `GameConfiguration`/level JSON, so old saves can be upgraded in place. When changing a persisted model's shape, bump the version and add a migration step rather than mutating the shape in place.

### Logging

Always take `ITetribloxLogger` via constructor injection instead of `UnityEngine.Debug.Log`. Three implementations are swapped by build type in `Bootstrapper`: `FileLogger` (editor/dev builds, writes to `persistentDataPath`), `ReleaseLogger` (release builds, errors only, allocation-conscious), `DevelopmentLogger` (console formatting used by `FileLogger`).

## Testing

NUnit `EditMode` tests live in [UnitTests.cs](Assets/_Project/Scripts/Tests/UnitTests.cs) (`Tetriblox.Tests` asmdef, gated by `UNITY_INCLUDE_TESTS`, referencing every other assembly). They use hand-written `MockLogger`/`MockEventBus` rather than a mocking framework — follow that pattern for new tests. Coverage focus: board resize/collision, steel-block clear protection, seeded bag piece distribution, deterministic replay playback, save version migration, and objective progress tracking.
