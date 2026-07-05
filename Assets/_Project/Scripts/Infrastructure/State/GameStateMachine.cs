using System;
using System.Collections.Generic;
using Tetriblox.Infrastructure.Logging;

namespace Tetriblox.Infrastructure.State
{
    /// <summary>
    /// Implements the centralized state machine orchestrating application lifecycle transitions.
    /// </summary>
    public class GameStateMachine : IGameStateMachine
    {
        private readonly ITetribloxLogger _logger;
        private readonly Dictionary<Type, IGameState> _states = new();
        
        /// <inheritdoc />
        public IGameState? CurrentState { get; private set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="GameStateMachine"/> class.
        /// </summary>
        /// <param name="logger">Logger dependency.</param>
        public GameStateMachine(ITetribloxLogger logger)
        {
            _logger = logger;
        }

        /// <inheritdoc />
        public void RegisterState<TState>(TState state) where TState : class, IGameState
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            
            Type type = typeof(TState);
            if (_states.ContainsKey(type))
            {
                _logger.Log(LogSeverity.Warning, $"State of type {type.Name} is already registered.", "STATE_MACHINE");
                return;
            }
            _states[type] = state;
        }

        /// <inheritdoc />
        public void TransitionTo<TState>() where TState : class, IGameState
        {
            Type type = typeof(TState);
            if (!_states.TryGetValue(type, out var state))
            {
                _logger.Log(LogSeverity.Error, $"Cannot transition to unregistered state: {type.Name}", "STATE_MACHINE");
                return;
            }

            _logger.Log(LogSeverity.Info, $"Transitioning from {(CurrentState != null ? CurrentState.GetType().Name : "NONE")} to {type.Name}", "STATE_MACHINE");

            CurrentState?.Exit();
            CurrentState = state;
            CurrentState.Enter();
        }
    }
}
