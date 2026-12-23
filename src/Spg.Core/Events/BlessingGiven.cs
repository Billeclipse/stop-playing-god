using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>The god blessed an area – food for the stockpile, joy for those nearby – or one villager and their house.</summary>
public sealed record BlessingGiven(long Tick, TilePos Centre, int VillagersTouched, double Food, bool Asked = false, int? VillagerId = null) : IDomainEvent;
