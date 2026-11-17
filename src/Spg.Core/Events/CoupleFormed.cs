namespace Spg.Core.Events;

/// <summary>Two villagers became partners; couples are the unit of reproduction.</summary>
public sealed record CoupleFormed(long Tick, int FemaleId, int MaleId) : IDomainEvent;
