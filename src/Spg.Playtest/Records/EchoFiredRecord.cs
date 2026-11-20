namespace Spg.Playtest.Records;

/// <summary>A consequence came back (a pardoned thief stole again, raiders came), with its feed text.</summary>
public sealed record EchoFiredRecord : PlaytestRecord
{
    public required string Kind { get; init; }

    public required string Text { get; init; }
}
