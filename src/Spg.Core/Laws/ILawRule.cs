using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>
/// One law's rule. A law looks at what a villager *intends* to do this tick; if the intention is relevant,
/// the compliance system rolls obey/break. Obeying replaces the intention; breaking lets it happen.
/// New laws = new implementations, nothing else changes.
/// </summary>
public interface ILawRule
{
    LawId Id { get; }

    /// <summary>The break-chance weights for this law.</summary>
    LawRuleConfig Weights(LawsConfig laws);

    /// <summary>True if this villager's current intention is something the law has an opinion on.</summary>
    bool IsRelevant(SimContext ctx, Villager villager);

    /// <summary>Rewrites the intention into the lawful one.</summary>
    void Obey(SimContext ctx, Villager villager);

    /// <summary>Called after the villager broke this law (lets a rule remember a decision for the day).</summary>
    void OnBroken(SimContext ctx, Villager villager)
    {
    }

    /// <summary>
    /// Applies an earlier decision without a new roll (e.g. someone who chose to rest today keeps resting).
    /// Returns true if handled, in which case no roll happens this tick.
    /// </summary>
    bool ApplyStandingDecision(SimContext ctx, Villager villager) => false;
}
