namespace Spg.Core.Events;

/// <summary>Mass defiance: for a while everybody breaks laws far more often.</summary>
public sealed record DefianceSpread(long Tick, long UntilHour) : IDomainEvent;
