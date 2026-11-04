using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>A house was finished. Housing is the slow, linear counterweight to exponential births.</summary>
public sealed record HouseBuilt(long Tick, int HouseId, TilePos Tile) : IDomainEvent;
