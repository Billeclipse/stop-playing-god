namespace Spg.Core.Runs;

/// <summary>Names of the run metrics the town hands to the judgment module (referenced from verdict.json).</summary>
public static class RunMetrics
{
    public const string AverageHappiness = "averageHappiness";
    public const string ChaosAtEnd = "chaosAtEnd";
    public const string HappinessAtEnd = "happinessAtEnd";
    public const string EndedByReset = "endedByReset";
    public const string YearsSufferingAfterLost = "yearsSufferingAfterLost";
    public const string PeakPopulation = "peakPopulation";
    public const string PopulationAtEnd = "populationAtEnd";
    public const string LawsBroken = "lawsBroken";
    public const string PeakChaos = "peakChaos";
}
