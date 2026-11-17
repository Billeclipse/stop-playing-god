namespace Spg.Core.Events;

/// <summary>THE RESET: the god wiped out everyone at once. Ends the run.</summary>
public sealed record ResetInvoked(long Tick, int PopulationWiped, double ChaosAtReset, double AverageHappinessAtReset) : IDomainEvent;
