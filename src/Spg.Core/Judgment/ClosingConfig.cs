namespace Spg.Core.Judgment;

/// <summary>
/// The Verdict's last two lines: what weighed most against the god and what spoke for them, in words – the scores behind
/// them stay hidden even after the run. <c>{what}</c> is the criterion's phrase from <see cref="What"/>.
/// </summary>
public sealed record ClosingConfig
{
    public required string AgainstText { get; init; }

    /// <summary>Instead of <see cref="AgainstText"/> when the outcome is Ambiguous: why it was not a Win.</summary>
    public required string KeptFromWinText { get; init; }

    public required string ForText { get; init; }

    public required string NothingAgainstText { get; init; }

    /// <summary>Ambiguous although nothing counted against the god.</summary>
    public required string TooLittleText { get; init; }

    public required string NothingForText { get; init; }

    /// <summary>What each criterion is about, by its id, worded for either line.</summary>
    public required IReadOnlyDictionary<string, ClosingPhrase> What { get; init; }
}
