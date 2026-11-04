using System.Text.Json;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.Serialization;

namespace Spg.Core.Runs;

/// <summary>
/// Compact record of a finished run plus its Verdict. Saved at the end of every run – the hook for future
/// meta-progression (skill trees, unlocks) which will read a history of these.
/// </summary>
public sealed record RunSummary
{
    public required long Seed { get; init; }

    public required RunEndReason EndReason { get; init; }

    public required long Ticks { get; init; }

    public required double Years { get; init; }

    public required int PeakPopulation { get; init; }

    public required int PopulationAtEnd { get; init; }

    public required int Births { get; init; }

    public required int Deaths { get; init; }

    public required IReadOnlyDictionary<DeathCause, int> DeathsByCause { get; init; }

    public required int LawsBroken { get; init; }

    /// <summary>Divine acts as the Restraint criterion counts them (<see cref="InterventionCounter"/>; Reset excluded).</summary>
    public required int DivineActs { get; init; }

    public required double PeakChaos { get; init; }

    public required double AverageHappiness { get; init; }

    public required int HousesBuilt { get; init; }

    public required Verdict Verdict { get; init; }

    public string ToJson() => JsonSerializer.Serialize(this, TownStateSerializer.Options);

    public static RunSummary FromJson(string json) =>
        JsonSerializer.Deserialize<RunSummary>(json, TownStateSerializer.Options) ?? throw new InvalidDataException("Empty summary.");
}
