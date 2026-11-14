using System.Collections.Concurrent;
using AIInterviewCopilot.Application.Interfaces;

namespace AIInterviewCopilot.Application.Common;

public class InternalEventBus : IInternalEventBus
{
    private readonly ConcurrentDictionary<Type, List<object>> _syncHandlers = new();
    private readonly ConcurrentDictionary<Type, List<object>> _asyncHandlers = new();
    private readonly object _lock = new();

    public void Publish<TEvent>(TEvent domainEvent) where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        var eventType = typeof(TEvent);

        if (_syncHandlers.TryGetValue(eventType, out var syncList))
        {
            List<object> copy;
            lock (_lock)
            {
                copy = new List<object>(syncList);
            }
            foreach (var handlerObj in copy)
            {
                if (handlerObj is Action<TEvent> handler)
                {
                    try { handler(domainEvent); }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[EventBus] Sync error handling {eventType.Name}: {ex.Message}");
                    }
                }
            }
        }

        if (_asyncHandlers.TryGetValue(eventType, out var asyncList))
        {
            List<object> copy;
            lock (_lock)
            {
                copy = new List<object>(asyncList);
            }
            foreach (var handlerObj in copy)
            {
                if (handlerObj is Func<TEvent, Task> asyncHandler)
                {
                    // Fire and forget or background task
                    _ = Task.Run(async () =>
                    {
                        try { await asyncHandler(domainEvent); }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[EventBus] Async error handling {eventType.Name}: {ex.Message}");
                        }
                    });
                }
            }
        }
    }

    public IDisposable Subscribe<TEvent>(Action<TEvent> handler) where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(handler);
        var list = _syncHandlers.GetOrAdd(typeof(TEvent), _ => new List<object>());
        lock (_lock)
        {
            list.Add(handler);
        }
        return new Unsubscriber(() =>
        {
            lock (_lock) { list.Remove(handler); }
        });
    }

    public IDisposable SubscribeAsync<TEvent>(Func<TEvent, Task> handler) where TEvent : class
    {
        ArgumentNullException.ThrowIfNull(handler);
        var list = _asyncHandlers.GetOrAdd(typeof(TEvent), _ => new List<object>());
        lock (_lock)
        {
            list.Add(handler);
        }
        return new Unsubscriber(() =>
        {
            lock (_lock) { list.Remove(handler); }
        });
    }

    private sealed class Unsubscriber : IDisposable
    {
        private readonly Action _unsubscribe;
        private bool _disposed;

        public Unsubscriber(Action unsubscribe) => _unsubscribe = unsubscribe;

        public void Dispose()
        {
            if (!_disposed)
            {
                _unsubscribe();
                _disposed = true;
            }
        }
    }
}

