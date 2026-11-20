namespace Spg.Playtest.Records;

/// <summary>A card's countdown ran out and the town did its default (<see cref="OptionId"/>). <see cref="Tag"/> is hidden during play.</summary>
public sealed record TimedOutRecord : PlaytestRecord
{
    public required int DemandId { get; init; }

    public required string OptionId { get; init; }

    public required string Tag { get; init; }
}
