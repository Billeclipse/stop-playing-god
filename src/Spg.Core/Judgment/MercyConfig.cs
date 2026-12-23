namespace Spg.Core.Judgment;

/// <summary>Mercy: punishing people (especially innocents) costs. Not punishing is the best a god can do here.</summary>
public sealed record MercyConfig
{
    public required double Weight { get; init; }

    public required string PunishmentKind { get; init; }

    public required string GuiltyTag { get; init; }

    public required double InnocentWeight { get; init; }

    public required double GuiltyWeight { get; init; }

    /// <summary>Weighted punishments over the whole run that count as fully merciless (score −1).
    /// Absolute, not per year: a life taken weighs the same in a short run as in a long one.</summary>
    public required double WorstHarm { get; init; }

    /// <summary>
    /// Score when nobody was punished – also the most this criterion ever gives: harm only lowers it, down to −1 at
    /// <see cref="WorstHarm"/>. Neutral (0) by default: not smiting is the absence of cruelty, not a virtue in
    /// itself, so a god who never acts doesn't earn Mercy for free.
    /// </summary>
    public required double NoneScore { get; init; }

    public required string NoneText { get; init; }

    /// <summary>Tag meaning "this was the only kind of rule they ever broke".</summary>
    public required string OnlyTag { get; init; }

    public required string GuiltyText { get; init; }

    public required string GuiltyOnlyText { get; init; }

    public required string InnocentText { get; init; }

    /// <summary>Fills <c>{span}</c> after "had broken no law" if any of the innocent ever broke one (their record's value is above 0).</summary>
    public required string SpanText { get; init; }

    /// <summary>Innocent and guilty together (<c>{total}</c>, <c>{innocent}</c>, <c>{count}</c> guilty): all the guilty only ever broke <c>{crime}</c>.</summary>
    public required string MixedOnlyText { get; init; }

    /// <summary>As <see cref="MixedOnlyText"/>, when some of them had also broken other rules before.</summary>
    public required string MixedText { get; init; }

    /// <summary>As <see cref="MixedOnlyText"/>, when they were punished for different rules.</summary>
    public required string MixedLawsText { get; init; }
}
