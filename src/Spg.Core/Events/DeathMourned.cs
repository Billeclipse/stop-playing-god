namespace Spg.Core.Events;

/// <summary>Someone died and these villagers mourn them (one event per death, never with an empty list).</summary>
public sealed record DeathMourned(long Tick, int DeadId, string DeadName, IReadOnlyList<int> MournerIds) : IDomainEvent;
