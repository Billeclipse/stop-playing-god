namespace Spg.Core.Events;

/// <summary>A player command could not be applied (e.g. not enough Divine Power).</summary>
public sealed record CommandRejected(long Tick, string Command, string Reason) : IDomainEvent;
