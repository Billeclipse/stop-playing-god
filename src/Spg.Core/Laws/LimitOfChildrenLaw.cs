using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>Couples who already have the allowed number of children must not try for another.</summary>
public sealed class LimitOfChildrenLaw : ILawRule
{
    public LawId Id => LawId.LimitOfChildren;

    public LawRuleConfig Weights(LawsConfig laws) => laws.LimitOfChildren;

    /// <summary>Rolled on the woman of the couple, for both of them.</summary>
    public bool IsRelevant(SimContext ctx, Villager v) =>
        v.Sex == Sex.Female && v.Activity == Activity.Reproduce && v.ChildrenCount >= ctx.Config.Laws.ChildLimit;

    public void Obey(SimContext ctx, Villager v)
    {
        v.Activity = Activity.Socialise;
        if (ctx.FindVillager(v.PartnerId) is { } partner)
        {
            partner.Activity = Activity.Socialise;
        }
    }
}
