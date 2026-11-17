using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>A house burned down; its residents are homeless now.</summary>
public sealed record HouseBurned(long Tick, int HouseId, TilePos Tile, int Deaths) : IDomainEvent;
