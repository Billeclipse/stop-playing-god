namespace Spg.Playtest.Records;

/// <summary>A power used outside a card: "bless", "smite", "inspire", "bless one", "inspire one" or "decree" (a law toggle). Type only.</summary>
public sealed record PowerUsedRecord : PlaytestRecord
{
    public required string Power { get; init; }
}
