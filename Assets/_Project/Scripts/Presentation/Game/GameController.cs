using UnityEngine;
using Tetriblox.Infrastructure.Events;
using Tetriblox.Infrastructure.Logging;
using Tetriblox.Gameplay;
using Tetriblox.Gameplay.Commands;
using Tetriblox.Gameplay.Pieces;
using Tetriblox.Puzzle;
using Tetriblox.Puzzle.Levels;

namespace Tetriblox.Presentation.Game
{
    /// <summary>
    /// MonoBehavior adapter driving game ticks, processing player inputs,
    /// and tracking active replay recordings.
    /// </summary>
    public class GameController : MonoBehaviour
    {
        private GameEngine? _engine;
        private PuzzleEngine? _puzzle;
        private IEventBus? _eventBus;
        private ITetribloxLogger? _logger;
        
        private ReplayRecorder? _recorder;
        private long _currentTick = 0;
        private bool _isRunning = false;

        private void Start()
        {
            // Resolve dependencies from the Bootstrapper container
            var bootstrapper = FindFirstObjectByType<Bootstrapper>();
            if (bootstrapper == null)
            {
                Debug.LogError("[GAME_CONTROLLER] Bootstrapper instance not found in scene!");
                return;
            }

            var container = bootstrapper.Container;
            _engine = container.Resolve<GameEngine>();
            _puzzle = container.Resolve<PuzzleEngine>();
            _eventBus = container.Resolve<IEventBus>();
            _logger = container.Resolve<ITetribloxLogger>();

            _recorder = new ReplayRecorder(_logger);

            // Bind tick count tracking from engine
            _engine.OnTickIncremented += (tick) => _currentTick = tick;
        }

        private void Update()
        {
            if (!_isRunning || _engine == null) return;

            // Tick simulation engine
            _engine.Update(Time.deltaTime);
        }

        /// <summary>
        /// Initiates gameplay simulation for a specific level.
        /// </summary>
        public void StartLevel(LevelDefinition level, int seed = 42)
        {
            if (_engine == null || _puzzle == null || _logger == null) return;

            _logger.Log(LogSeverity.Info, $"Controller starting level: {level.Id}", "GAMEPLAY_CONTROLLER");
            
            // Choose piece provider: if piece sequence list exists, use LevelSequence, else BagRandom
            IPieceProvider provider;
            if (level.PieceSequence != null && level.PieceSequence.Count > 0)
            {
                var bag = new BagRandomPieceProvider(_engine.RandomProvider);
                var list = _puzzle.Objectives.CreateObjectiveInstance_ConvertPieceList(level.PieceSequence, _engine.RandomProvider);
                provider = list;
            }
            else
            {
                provider = new BagRandomPieceProvider(_engine.RandomProvider);
            }

            _currentTick = 0;
            _recorder?.StartRecording();

            _puzzle.StartLevel(level, provider, seed);
            _isRunning = true;
        }

        /// <summary>
        /// Submits a gameplay command for simulator execution.
        /// </summary>
        public void DispatchCommand(IGameplayCommand command)
        {
            if (!_isRunning || _engine == null) return;

            bool success = _engine.ExecuteCommand(command);
            if (success && _recorder != null)
            {
                _recorder.Record(command, _currentTick);
            }
        }

        /// <summary>
        /// Toggles simulation execution active state.
        /// </summary>
        public void SetRunning(bool run)
        {
            _isRunning = run;
        }

        private void OnDestroy()
        {
            if (_engine != null)
            {
                _engine.OnTickIncremented -= (tick) => _currentTick = tick;
            }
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
