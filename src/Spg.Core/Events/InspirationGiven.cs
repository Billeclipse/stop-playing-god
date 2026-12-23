using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>The god inspired an area, or one villager: obedience rises for a while (and in one villager part of it stays).</summary>
public sealed record InspirationGiven(long Tick, TilePos Centre, int VillagersTouched, int? VillagerId = null) : IDomainEvent;
