namespace Spg.Core.Config;

/// <summary>The Ringleader card (docs/design-v0.3.md §B6): smite them, inspire them, or let it burn out.</summary>
public sealed record RingleaderCardConfig
{
    /// <summary>Relative chance that a due demand is about a ringleader, among the kinds someone could raise.</summary>
    public required double Weight { get; init; }

    public required double OpenYears { get; init; }

    /// <summary>The town brings at most one ringleader before the god in this many years.</summary>
    public required double CooldownYears { get; init; }

    /// <summary>Friends they have stirred at least.</summary>
    public required int MinStirred { get; init; }

    /// <summary>Card claim (<c>{name}</c>).</summary>
    public required string Title { get; init; }

    public required IReadOnlyList<string> Speech { get; init; }

    public required string SmiteLabel { get; init; }

    public required string InspireLabel { get; init; }

    public required string BurnOutLabel { get; init; }

    /// <summary>Feed lines (<c>{name}</c>).</summary>
    public required string SmittenText { get; init; }

    public required string InspiredText { get; init; }

    public required string BurnOutText { get; init; }
}
