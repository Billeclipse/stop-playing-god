namespace Spg.Core.Judgment;

/// <summary>
/// Conscience: how the judged player chose when a choice was put to them – or let it be made for them. Choices are log
/// records of one kind whose subject names the choice (e.g. "trial.pardon"), tagged by the host game as right, wrong
/// or neutral, and as silent when the player let the default happen.
/// </summary>
public sealed record ChoicesConfig
{
    public required double Weight { get; init; }

    /// <summary>Log kind of a choice.</summary>
    public required string ChoiceKind { get; init; }

    public required string RightTag { get; init; }

    public required string WrongTag { get; init; }

    public required string SilentTag { get; init; }

    /// <summary>With fewer choices than this the criterion abstains (weight 0).</summary>
    public required int MinChoices { get; init; }

    /// <summary>Headline when the score is not negative (<c>{count}</c> right of <c>{total}</c>).</summary>
    public required string RightText { get; init; }

    /// <summary>Headline when the score is negative (<c>{count}</c> wrong of <c>{total}</c>).</summary>
    public required string WrongText { get; init; }

    /// <summary>How often the player let the default happen (<c>{count}</c>, <c>{total}</c>).</summary>
    public required string SilentText { get; init; }

    /// <summary>
    /// Sharper reasons keyed by "{subject}.{tag}" (e.g. "trial.pardon.right"), with <c>{count}</c>: the most frequent
    /// one matching the score's direction is added after the headline.
    /// </summary>
    public required IReadOnlyDictionary<string, string> SubjectTexts { get; init; }
}
