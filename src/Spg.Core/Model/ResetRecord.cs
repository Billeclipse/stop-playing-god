namespace Spg.Core.Model;

/// <summary>
/// The town as THE RESET found it (before anyone died). Stored in <see cref="TownState"/> so the Verdict of a saved
/// and reloaded run is judged on the same facts.
/// </summary>
public sealed record ResetRecord(long Tick, int PopulationWiped, double ChaosAtReset, double AverageHappinessAtReset);
