using Spg.Core.Model;

namespace Spg.Core.Events;

/// <summary>A tie is over: it faded, gave way to a new friend, became family, or one of the two died.</summary>
public sealed record TieEnded(long Tick, int VillagerId, int OtherId, TieKind Kind) : IDomainEvent;
