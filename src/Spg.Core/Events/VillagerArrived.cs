namespace Spg.Core.Events;

/// <summary>
/// Someone settled in town: a wanderer (keeps the early gene pool from being only siblings), or – when
/// <paramref name="Invited"/> – one of the strangers the god or the town let in through the gate.
/// </summary>
public sealed record VillagerArrived(long Tick, int VillagerId, bool Invited = false) : IDomainEvent;
