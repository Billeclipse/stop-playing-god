namespace Spg.Playtest.Records;

/// <summary>
/// The inspector now shows <see cref="VillagerId"/> (null = nobody: deselected). <see cref="How"/> is "map", "board",
/// "find" or "deselect" (<see cref="PlaytestNames"/>). Inspecting a card's subject is a check of that card.
/// </summary>
public sealed record InspectedRecord : PlaytestRecord
{
    public int? VillagerId { get; init; }

    public required string How { get; init; }
}
