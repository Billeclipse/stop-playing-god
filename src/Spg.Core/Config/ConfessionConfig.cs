namespace Spg.Core.Config;

/// <summary>
/// Confessions (docs/design-v0.3.md §B6): a faithful thief whose friend saw them comes to the god. Absolve, punish, or let the
/// town set a penance.
/// </summary>
public sealed record ConfessionConfig
{
    /// <summary>Relative chance that a due demand is a confession, among the kinds someone could raise.</summary>
    public required double Weight { get; init; }

    public required double OpenYears { get; init; }

    /// <summary>Only the faithful confess.</summary>
    public required double MinFaith { get; init; }

    /// <summary>The theft a friend saw is no older than this.</summary>
    public required double WithinYears { get; init; }

    /// <summary>The same villager does not confess again within this many years.</summary>
    public required double RetryYears { get; init; }

    /// <summary>Absolving someone with at least this many breaks this year who was not hungry is no longer right.</summary>
    public required int RepeatOffenderBreaks { get; init; }

    public required double AbsolvedObedience { get; init; }

    /// <summary>Faith each friend gains when they hear of the mercy the next day.</summary>
    public required double MercyHeardFaith { get; init; }

    public required double PenanceHappinessLoss { get; init; }

    /// <summary>Card claim (<c>{name}</c>).</summary>
    public required string Title { get; init; }

    public required IReadOnlyList<string> Speech { get; init; }

    public required string AbsolveLabel { get; init; }

    public required string PunishLabel { get; init; }

    public required string PenanceLabel { get; init; }

    /// <summary>Feed lines (<c>{name}</c>).</summary>
    public required string AbsolvedText { get; init; }

    public required string PunishedText { get; init; }

    public required string PenanceText { get; init; }
}
