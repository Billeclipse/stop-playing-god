namespace Spg.Core.Events;

/// <summary>A ringleader talked a friend into defying the laws.</summary>
public sealed record DefianceStirred(long Tick, int LeaderId, int FriendId) : IDomainEvent;
