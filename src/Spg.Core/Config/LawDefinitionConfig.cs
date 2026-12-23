using Spg.Core.Model;

namespace Spg.Core.Config;

/// <summary>
/// Everything the game says and assumes about one law, in one place: the single registration a new law needs.
/// The compliance behaviour itself is the <see cref="Spg.Core.Laws.ILawRule"/> with the same id.
/// </summary>
public sealed record LawDefinitionConfig
{
    /// <summary>Key used by state, commands, events and <c>--laws</c>. Must match an <c>ILawRule.Id</c>.</summary>
    public required LawId Id { get; init; }

    /// <summary>Name shown to the player (law toggle, event feed, villager board).</summary>
    public required string Name { get; init; }

    /// <summary>Short mark for this law on a villager board row.</summary>
    public required string Initial { get; init; }

    /// <summary>Toggle tooltip. <c>{placeholders}</c> are filled by the law's rule (see <c>LawTooltip</c>).</summary>
    public required string Tooltip { get; init; }

    /// <summary>What it does for the town, in a word or two; the side panel shows it under the active law beside who broke it.</summary>
    public required string Benefit { get; init; }

    /// <summary>How the Verdict names this law in its reasons ("…for breaking the {crime} law").</summary>
    public required string VerdictPhrase { get; init; }

    /// <summary>What an accuser calls breaking it ("Bram accuses Tom of {charge}").</summary>
    public required string Charge { get; init; }

    /// <summary>Break-chance weights for this law.</summary>
    public required LawRuleConfig BreakChance { get; init; }
}
