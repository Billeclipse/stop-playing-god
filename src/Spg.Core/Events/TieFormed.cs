using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>Two villagers now have a tie; mutual for a friendship.</summary>
public sealed record TieFormed(long Tick, int VillagerId, int OtherId, TieKind Kind) : IDomainEvent;
