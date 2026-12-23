namespace Spg.Core.Events;

/// <summary>The town has a new prophet.</summary>
public sealed record ProphetRose(long Tick, int VillagerId) : IDomainEvent;
