namespace Spg.Core.Events;

/// <summary>A player command could not be applied (e.g. not enough Divine Power). An empty <paramref name="Reason"/> means there is nothing to tell the player.</summary>
public sealed record CommandRejected(long Tick, string Command, string Reason) : IDomainEvent;
