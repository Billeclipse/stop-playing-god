namespace Spg.Core.Events;

/// <summary>A demand was raised: a new card with a countdown. <paramref name="SubjectId"/> is the villager it is about, if any.</summary>
public sealed record DemandRaised(long Tick, int DemandId, string Kind, int? SubjectId, string Title, string Speech) : IDomainEvent;
