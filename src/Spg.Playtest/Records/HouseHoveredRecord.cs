namespace Spg.Playtest.Records;

/// <summary>The house under the mouse changed (null = no house any more). Hovering a subject's house is a check.</summary>
public sealed record HouseHoveredRecord : PlaytestRecord
{
    public int? HouseId { get; init; }
}
