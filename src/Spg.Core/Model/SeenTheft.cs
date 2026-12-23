namespace Spg.Core.Model;

/// <summary>A villager's latest theft that a friend saw – what may weigh on them until they confess (docs/design-v0.3.md §B6).</summary>
/// <param name="Tick">When it happened.</param>
/// <param name="FriendId">The friend who saw it.</param>
/// <param name="Hunger">How hungry the thief was: the confession's deciding fact.</param>
public sealed record SeenTheft(long Tick, int FriendId, double Hunger);
