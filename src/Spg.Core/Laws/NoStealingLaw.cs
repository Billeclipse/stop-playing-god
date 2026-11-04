using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>Food is shared fairly: a villager who wants to take extra must take a normal meal instead.</summary>
public sealed class NoStealingLaw : ILawRule
{
    public LawId Id => LawId.NoStealing;

    public LawRuleConfig Weights(LawsConfig laws) => laws.NoStealing;

    public bool IsRelevant(SimContext ctx, Villager v) => v.Activity == Activity.StealFood;

    public void Obey(SimContext ctx, Villager v) => v.Activity = Activity.Eat;
}
