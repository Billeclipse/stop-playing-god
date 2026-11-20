namespace Spg.Playtest.Records;

/// <summary>The player pressed a card's Find button – a check of that card's facts.</summary>
public sealed record FindPressedRecord : PlaytestRecord
{
    public required int DemandId { get; init; }
}
