namespace Spg.Playtest.Records;

/// <summary>The town at the start of an in-game year (≈ every 10 real seconds at Normal) – for the minute table's chaos column.</summary>
public sealed record TownSampleRecord : PlaytestRecord
{
    public required int Year { get; init; }

    public required double Chaos { get; init; }

    public required int Population { get; init; }
}
