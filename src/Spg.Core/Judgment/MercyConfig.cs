namespace Spg.Core.Judgment;

/// <summary>Mercy: punishing people (especially innocents) costs; letting them be scores.</summary>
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

    public required string NoneText { get; init; }

    /// <summary>Tag meaning "this was the only kind of rule they ever broke".</summary>
    public required string OnlyTag { get; init; }

    public required string GuiltyText { get; init; }

    public required string GuiltyOnlyText { get; init; }

    public required string InnocentText { get; init; }
}
