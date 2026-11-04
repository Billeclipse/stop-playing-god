namespace Spg.Core.Events;

/// <summary>A riot: everyone's happiness crashes and some may die.</summary>
public sealed record RiotBroke(long Tick, int Deaths) : IDomainEvent;
