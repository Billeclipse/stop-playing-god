namespace Spg.Playtest.Records;

/// <summary>The mouse entered a card for the first time (recorded once per card): the player at least looked at it.</summary>
public sealed record CardHoveredRecord : PlaytestRecord
{
    public required int DemandId { get; init; }
}
