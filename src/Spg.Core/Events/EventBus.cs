namespace Spg.Core.Events;

/// <summary>
/// Default synchronous <see cref="IEventBus"/>. Handlers run in subscription order on the caller's thread,
/// which keeps event delivery deterministic.
/// </summary>
public sealed class EventBus : IEventBus
{
    private readonly List<Subscription> _subscriptions = new();

    /// <inheritdoc />
    public void Publish(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);

        // Snapshot so handlers may subscribe/unsubscribe while we dispatch.
        var snapshot = _subscriptions.ToArray();
        foreach (var subscription in snapshot)
        {
            if (subscription.IsActive && subscription.EventType.IsInstanceOfType(domainEvent))
            {
                subscription.Invoke(domainEvent);
            }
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
