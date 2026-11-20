namespace Spg.Playtest.Records;

/// <summary>Core refused a command (e.g. while paused, or not enough power) – where "look, not answer" bites.</summary>
public sealed record CommandRejectedRecord : PlaytestRecord
{
    /// <summary>The command's type name, e.g. "BlessCommand".</summary>
    public required string Command { get; init; }

    public required string Reason { get; init; }

    public required bool Paused { get; init; }
}
