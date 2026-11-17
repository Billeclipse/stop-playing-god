namespace Spg.Core.Config;

/// <summary>
/// Words for one sort of prayer (a need or a whim of one kind). Templates may use <c>{name}</c>, <c>{law}</c>,
/// <c>{hunger}</c>, <c>{happiness}</c>, <c>{residents}</c> and <c>{capacity}</c>.
/// They live in config so the tell between need and whim can be tuned without a code change.
/// </summary>
public sealed record PetitionTextsConfig
{
    /// <summary>What the petitioner says; one is picked per prayer.</summary>
    public required IReadOnlyList<string> Speech { get; init; }

    /// <summary>The checkable facts shown on the card (the tell between need and whim – facts, never the label).</summary>
    public required string Detail { get; init; }

    /// <summary>Event-feed line when the prayer is granted.</summary>
    public required string Granted { get; init; }

    /// <summary>Event-feed line when the prayer lapses unanswered.</summary>
    public required string Lapsed { get; init; }
}
