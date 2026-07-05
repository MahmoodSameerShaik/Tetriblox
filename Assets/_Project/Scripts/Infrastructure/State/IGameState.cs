namespace Tetriblox.Infrastructure.State
{
    /// <summary>
    /// Interface representing a state in the Game State Machine.
    /// </summary>
    public interface IGameState
    {
        /// <summary>
        /// Called when the state machine enters this state.
        /// </summary>
        void Enter();

        /// <summary>
        /// Called when the state machine exits this state.
        /// </summary>
        void Exit();
    }

    /// <summary>
    /// Interface for the centralized Game State Machine managing application lifecycle states.
    /// </summary>
    public interface IGameStateMachine
    {
        /// <summary>
        /// Gets the current active game state.
        /// </summary>
        IGameState? CurrentState { get; }

        /// <summary>
        /// Registers a state instance in the state machine.
        /// </summary>
        void RegisterState<TState>(TState state) where TState : class, IGameState;

        /// <summary>
        /// Transition the game state machine to the specified state type.
        /// </summary>
        void TransitionTo<TState>() where TState : class, IGameState;
    }
}
