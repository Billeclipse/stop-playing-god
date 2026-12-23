namespace Spg.Core.Config;

/// <summary>
/// Feuds (docs/design-v0.3.md §B6): two families with crossed grudges come before the god. Side with one, make peace, or let
/// them fight.
/// </summary>
public sealed record FeudConfig
{
    /// <summary>Relative chance that a due demand is a feud, among the kinds someone could raise.</summary>
    public required double Weight { get; init; }

    public required double OpenYears { get; init; }

    /// <summary>No second feud card within this many years.</summary>
    public required double CooldownYears { get; init; }

    /// <summary>Faith everyone in the favoured family gains.</summary>
    public required double FavouredFaith { get; init; }

    /// <summary>Happiness everyone in both families gains from peace.</summary>
    public required double PeaceHappiness { get; init; }

    /// <summary>Card claim (<c>{a}</c>, <c>{b}</c>: the families' names).</summary>
    public required string Title { get; init; }

    /// <summary>How a family is called by its surname (<c>{surnames}</c>: in the plural).</summary>
    public required string FamilyName { get; init; }

    /// <summary>The short form on its button (<c>{surnames}</c>); the first name of who stands for it when both share a surname.</summary>
    public required string SideLabel { get; init; }

    /// <summary>How a family is called when both share a surname (<c>{name}</c>: full name of who stands for it).</summary>
    public required string KinName { get; init; }

    public required IReadOnlyList<string> Speech { get; init; }

    public required string PeaceLabel { get; init; }

    /// <summary>Feed lines (<c>{a}</c>, <c>{b}</c>; siding: <c>{favoured}</c>, <c>{other}</c>).</summary>
    public required string SidedText { get; init; }

    public required string PeaceText { get; init; }

    public required string FightText { get; init; }
}
