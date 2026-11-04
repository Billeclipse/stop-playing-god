namespace Spg.Core.Judgment;

/// <summary>"If the outcome is X and criterion Y mattered most, call the god Z."</summary>
public sealed record TitleRule
{
    public required VerdictOutcome Outcome { get; init; }

    public required string Criterion { get; init; }

    public required string Title { get; init; }
}
