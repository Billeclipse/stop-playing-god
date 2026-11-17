namespace Spg.Core.Events;

/// <summary>A child was born. Drives the population curve and birth visuals.</summary>
public sealed record VillagerBorn(long Tick, int VillagerId, int MotherId, int FatherId) : IDomainEvent;
