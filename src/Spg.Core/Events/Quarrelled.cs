namespace Spg.Core.Events;

/// <summary>Someone met the one they hold a grudge against; <paramref name="Fight"/> when it came to blows.</summary>
public sealed record Quarrelled(long Tick, int HolderId, int TargetId, bool Fight) : IDomainEvent;
