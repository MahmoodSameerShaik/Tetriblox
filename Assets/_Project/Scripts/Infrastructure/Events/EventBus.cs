using System;
using System.Collections.Generic;

namespace Tetriblox.Infrastructure.Events
{
    /// <summary>
    /// Type-safe Event Bus routing events to registered handlers.
    /// Thread-safe and designed to avoid runtime memory allocations where possible.
    /// </summary>
    public class EventBus : IEventBus
    {
        private readonly Dictionary<Type, List<object>> _subscribers = new();
        private readonly object _lockObj = new();

        /// <inheritdoc />
        public void Publish<T>(T eventData) where T : class, IEvent
        {
            if (eventData == null) throw new ArgumentNullException(nameof(eventData));

            List<object>? handlersCopy = null;
            lock (_lockObj)
            {
                Type eventType = typeof(T);
                if (_subscribers.TryGetValue(eventType, out var handlers))
                {
                    // Create a shallow copy to prevent modification errors if subscribers alter subscriptions during callback execution
                    handlersCopy = new List<object>(handlers);
                }
            }

            if (handlersCopy != null)
            {
                foreach (var handler in handlersCopy)
                {
                    if (handler is Action<T> action)
                    {
                        try
                        {
                            action.Invoke(eventData);
                        }
                        catch (Exception ex)
                        {
                            // Catch and print exceptions raised by subscribers so they don't break the dispatch chain
                            UnityEngine.Debug.LogError($"[EVENT_BUS] Exception thrown in handler for {typeof(T).Name}: {ex}");
                        }
                    }
                }
            }
        }

        /// <inheritdoc />
        public void Subscribe<T>(Action<T> handler) where T : class, IEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            lock (_lockObj)
            {
                Type eventType = typeof(T);
                if (!_subscribers.TryGetValue(eventType, out var handlers))
                {
                    handlers = new List<object>();
                    _subscribers[eventType] = handlers;
                }

                if (!handlers.Contains(handler))
                {
                    handlers.Add(handler);
                }
            }
        }

        /// <inheritdoc />
        public void Unsubscribe<T>(Action<T> handler) where T : class, IEvent
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));

            lock (_lockObj)
            {
                Type eventType = typeof(T);
                if (_subscribers.TryGetValue(eventType, out var handlers))
                {
                    handlers.Remove(handler);
                    if (handlers.Count == 0)
                    {
                        _subscribers.Remove(eventType);
                    }
                }
            }
        }
    }
}
