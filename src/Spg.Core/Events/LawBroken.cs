using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>A villager broke an active law. Raises chaos; the presentation flashes red.</summary>
public sealed record LawBroken(long Tick, int VillagerId, LawId Law) : IDomainEvent;
