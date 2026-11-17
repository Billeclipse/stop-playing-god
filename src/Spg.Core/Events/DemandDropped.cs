namespace Spg.Core.Events;

/// <summary>
/// A demand left the queue unjudged: it could no longer be answered (the subject died, the law is already gone, the
/// valley is full) or the god could no longer answer at all.
/// </summary>
public sealed record DemandDropped(long Tick, int DemandId, string Kind) : IDomainEvent;
