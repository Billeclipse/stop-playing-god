namespace Spg.Playtest.Records;

/// <summary>A card left unjudged (its subject died, the god could no longer answer…). <see cref="Reason"/> is the host's words.</summary>
public sealed record DroppedRecord : PlaytestRecord
{
    public required int DemandId { get; init; }

    public required string Reason { get; init; }
}
