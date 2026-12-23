namespace Spg.Core.Config;

/// <summary>The Prophet card (docs/design-v0.3.md §B6, D122): confirm the claim, denounce it, or let it stand.</summary>
public sealed record ProphetCardConfig
{
    /// <summary>Relative chance that a due demand is a prophet's claim, among the kinds someone could raise.</summary>
    public required double Weight { get; init; }

    public required double OpenYears { get; init; }

    /// <summary>Years between two claims.</summary>
    public required double CooldownYears { get; init; }

    /// <summary>Chance that a claim is true, whatever laws are active.</summary>
    public required double TrueChance { get; init; }

    /// <summary>Faith each friend of a confirmed prophet gains.</summary>
    public required double ConfirmedFaith { get; init; }

    /// <summary>What each friendship of a denounced prophet loses.</summary>
    public required double DenouncedStrain { get; init; }

    /// <summary>Resentment of a denounced prophet's friends, as a share of what a violent death leaves.</summary>
    public required double DenouncedResentment { get; init; }

    /// <summary>Obedience each friend loses when a false claim is left standing.</summary>
    public required double FalseStandingObedienceLoss { get; init; }

    /// <summary>Card claims (<c>{name}</c>, <c>{act}</c> = the law's <c>charge</c>).</summary>
    public required string ForbidsTitle { get; init; }

    public required string AllowsTitle { get; init; }

    public required IReadOnlyList<string> Speech { get; init; }

    public required string ConfirmLabel { get; init; }

    public required string DenounceLabel { get; init; }

    public required string StandLabel { get; init; }

    /// <summary>Feed lines (<c>{name}</c>).</summary>
    public required string ConfirmedText { get; init; }

    public required string DenouncedText { get; init; }

    public required string StandText { get; init; }
}
