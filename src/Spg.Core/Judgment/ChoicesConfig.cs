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

    /// <summary>
    /// Headlines by which of the three kinds there are, keyed as <see cref="RulingKey"/> says, so no sentence counts a zero
    /// and neutral choices never read as mistakes (<c>{total}</c>, <c>{right}</c>, <c>{wrong}</c>, <c>{neither}</c>; D136).
    /// </summary>
    public required IReadOnlyDictionary<string, string> RulingTexts { get; init; }

    /// <summary>The key of a headline, e.g. "right+neither".</summary>
    public static string RulingKey(bool right, bool wrong, bool neither) =>
        string.Join('+', new[] { right ? "right" : null, wrong ? "wrong" : null, neither ? "neither" : null }.OfType<string>());

    /// <summary>How often the player let the default happen (<c>{count}</c>, <c>{total}</c>).</summary>
    public required string SilentText { get; init; }

    /// <summary>
    /// Sharper reasons keyed by "{subject}.{tag}" (e.g. "trial.pardon.right"), with <c>{count}</c>: the most frequent
    /// one matching the score's direction is added after the headline.
    /// </summary>
    public required IReadOnlyDictionary<string, string> SubjectTexts { get; init; }
}
