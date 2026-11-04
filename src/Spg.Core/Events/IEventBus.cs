namespace Spg.Core.Events;

/// <summary>
/// Minimal publish/subscribe channel between the simulation and its observers. An interface (not a static
/// event) so each run owns its own bus and tests can observe one run in isolation.
/// </summary>
public interface IEventBus
{
    /// <summary>Delivers <paramref name="domainEvent"/> synchronously to every matching subscriber.</summary>
    void Publish(IDomainEvent domainEvent);

    /// <summary>
    /// Subscribes to events of type <typeparamref name="T"/> (including subtypes / implementers).
    /// Dispose the returned handle to unsubscribe.
    /// </summary>
    IDisposable Subscribe<T>(Action<T> handler)
        where T : IDomainEvent;
}
