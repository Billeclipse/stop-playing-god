namespace Spg.Core.Events;

/// <summary>Chaos reached the lost level for the first time. The run goes on – the god must choose to Reset or watch.</summary>
public sealed record TownLost(long Tick) : IDomainEvent;
