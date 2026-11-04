namespace Spg.Core.Events;

/// <summary>A wanderer settled in town (keeps the early gene pool from being only siblings).</summary>
public sealed record VillagerArrived(long Tick, int VillagerId) : IDomainEvent;
