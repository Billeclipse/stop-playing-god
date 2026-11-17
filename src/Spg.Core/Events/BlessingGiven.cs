using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>The god blessed an area: food for the stockpile, joy for those nearby.</summary>
public sealed record BlessingGiven(long Tick, TilePos Centre, int VillagersTouched, double Food, bool Asked = false) : IDomainEvent;
