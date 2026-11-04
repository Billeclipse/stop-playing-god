using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>The god inspired an area: obedience rises for a while.</summary>
public sealed record InspirationGiven(long Tick, TilePos Centre, int VillagersTouched) : IDomainEvent;
