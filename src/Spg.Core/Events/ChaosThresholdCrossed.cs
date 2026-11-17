namespace Spg.Core.Events;

/// <summary>Chaos rose above (or fell below) one of the configured levels.</summary>
public sealed record ChaosThresholdCrossed(long Tick, double Level, bool Rising) : IDomainEvent;
