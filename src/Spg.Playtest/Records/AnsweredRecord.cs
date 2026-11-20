namespace Spg.Playtest.Records;

/// <summary>
/// The god answered a card. The record's time is when the player decided (the click); <see cref="LandedTick"/> is the
/// tick the answer was applied (the next tick boundary). <see cref="Tag"/> is hidden during play: right / wrong /
/// neutral, or need / whim for a prayer.
/// </summary>
public sealed record AnsweredRecord : PlaytestRecord
{
    public required int DemandId { get; init; }

    public required string OptionId { get; init; }

    public required string Tag { get; init; }

    /// <summary>Divine Power the option cost.</summary>
    public required double Cost { get; init; }

    public required long LandedTick { get; init; }
}
