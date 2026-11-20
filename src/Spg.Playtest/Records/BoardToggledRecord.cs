namespace Spg.Playtest.Records;

/// <summary>The villager board was opened or closed.</summary>
public sealed record BoardToggledRecord : PlaytestRecord
{
    public required bool Open { get; init; }
}
