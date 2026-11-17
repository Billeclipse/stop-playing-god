namespace Spg.Core.Events;

/// <summary>
/// Default synchronous <see cref="IEventBus"/>. Handlers run in subscription order on the caller's thread,
/// which keeps event delivery deterministic. A throwing handler never stops the others from receiving the event
/// (nor aborts the tick halfway): with an error callback the exception is reported and delivery continues;
/// without one, delivery completes and then the exception is rethrown (strict, for tests and tools).
/// </summary>
public sealed class EventBus : IEventBus
{
    private readonly List<Subscription> _subscriptions = new();
    private readonly Action<Exception, IDomainEvent>? _onHandlerError;

    /// <summary>Creates a bus; <paramref name="onHandlerError"/> receives handler exceptions instead of rethrowing them.</summary>
    public EventBus(Action<Exception, IDomainEvent>? onHandlerError = null)
    {
        _onHandlerError = onHandlerError;
    }

    /// <summary>Handler exceptions seen so far (reported or rethrown).</summary>
    public int HandlerErrors { get; private set; }

    /// <inheritdoc />
    public void Publish(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        // Snapshot so handlers may subscribe/unsubscribe while we dispatch.
        var snapshot = _subscriptions.ToArray();
        List<Exception>? failures = null;
        foreach (var subscription in snapshot)
        {
            if (!subscription.IsActive || !subscription.EventType.IsInstanceOfType(domainEvent))
            {
                continue;
            }

            try
            {
                subscription.Invoke(domainEvent);
            }
            catch (Exception ex)
            {
                HandlerErrors++;
                if (_onHandlerError is not null)
                {
                    _onHandlerError(ex, domainEvent);
                }
                else
                {
                    (failures ??= new List<Exception>()).Add(ex);
                }
            }
        }

        if (failures is { Count: 1 })
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failures[0]).Throw();
        }

        if (failures is { Count: > 1 })
        {
            throw new AggregateException($"{failures.Count} event handlers failed for {domainEvent.GetType().Name}.", failures);
        }
    }

    /// <inheritdoc />
    public IDisposable Subscribe<T>(Action<T> handler)
        where T : IDomainEvent
    {
        ArgumentNullException.ThrowIfNull(handler);
        var subscription = new Subscription(typeof(T), e => handler((T)e), this);
        _subscriptions.Add(subscription);
        return subscription;
    }

    private void Remove(Subscription subscription) => _subscriptions.Remove(subscription);

    private sealed class Subscription(Type eventType, Action<IDomainEvent> invoke, EventBus owner) : IDisposable
    {
        public Type EventType { get; } = eventType;

        public bool IsActive { get; private set; } = true;

        public void Invoke(IDomainEvent e) => invoke(e);

        public void Dispose()
        {
            if (!IsActive)
            {
                return;
            }

            IsActive = false;
            owner.Remove(this);
        }
    }
}
