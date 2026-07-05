using System;

namespace Tetriblox.Infrastructure.Events
{
    /// <summary>
    /// Event bus interface for publishing and subscribing to game events.
    /// Enables decoupled communication across game systems.
    /// </summary>
    public interface IEventBus
    {
        /// <summary>
        /// Publishes an event to all active subscribers.
        /// </summary>
        /// <typeparam name="T">The type of the event.</typeparam>
        /// <param name="eventData">The event details.</param>
        void Publish<T>(T eventData) where T : class, IEvent;

        /// <summary>
        /// Subscribes a handler to a specific event type.
        /// </summary>
        /// <typeparam name="T">The type of the event to listen for.</typeparam>
        /// <param name="handler">Callback action triggered when the event is published.</param>
        void Subscribe<T>(Action<T> handler) where T : class, IEvent;

        /// <summary>
        /// Unsubscribes a handler from a specific event type.
        /// </summary>
        /// <typeparam name="T">The type of the event.</typeparam>
        /// <param name="handler">Callback action to remove.</param>
        void Unsubscribe<T>(Action<T> handler) where T : class, IEvent;
    }
}
