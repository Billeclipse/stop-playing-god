namespace Spg.Core.Events;

/// <summary>Two friends met at the plaza, in the fields or at the temple, and both are a little happier for it.</summary>
public sealed record FriendsChatted(long Tick, int VillagerId, int FriendId) : IDomainEvent;
