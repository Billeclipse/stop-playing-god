using Spg.Core.Model;

namespace Spg.Core.World;

/// <summary>
/// Shared, side-effect-free answers about families ("can these two pair?", "may this couple try for a child?")
/// used by several systems, so the rule lives in one place.
/// </summary>
public static class FamilyRules
{
    /// <summary>Parents/children and (half-)siblings may not pair. Cousins may.</summary>
    public static bool AreCloseRelatives(Villager a, Villager b) =>
        a.Id == b.MotherId || a.Id == b.FatherId || b.Id == a.MotherId || b.Id == a.FatherId ||
        (a.MotherId is not null && a.MotherId == b.MotherId) ||
        (a.FatherId is not null && a.FatherId == b.FatherId);

    /// <summary>Close family by id, partner included – never by a shared surname.</summary>
    public static bool AreKin(Villager a, Villager b) => a.PartnerId == b.Id || AreCloseRelatives(a, b);

    public static bool IsSingleAdult(SimContext ctx, Villager v) =>
        v.Stage == LifeStage.Adult && v.PartnerId is null && v.PendingDeath is null &&
        ctx.YearsOld(v) <= ctx.Config.Housing.PairingMaxAgeYears;

    public static bool CanPair(Villager a, Villager b) => a.Sex != b.Sex && !AreCloseRelatives(a, b);

    /// <summary>
    /// True if this woman and her partner may try for a child right now (ignores laws). Never in a lost town: nobody
    /// is born into it, which is what lets it die out.
    /// </summary>
    public static bool CanTryForChild(SimContext ctx, Villager woman)
    {
        if (ctx.State.IsLost)
        {
            return false;
        }

        var cfg = ctx.Config.Reproduction;
        if (woman.Sex != Sex.Female || woman.Stage != LifeStage.Adult || woman.PendingDeath is not null ||
            woman.HomeId is null || ctx.Hour < woman.FertileAfterHour ||
            ctx.YearsOld(woman) > cfg.FertileMaxAgeYears ||
            woman.Needs.Hunger > ctx.Config.Decision.ReproduceMaxHunger)
        {
            return false;
        }

        if (ctx.State.Food < cfg.MinFoodPerCapita * ctx.State.Villagers.Count || ctx.State.Villagers.Count >= cfg.PopulationCap)
        {
            return false;
        }

        var partner = ctx.FindVillager(woman.PartnerId);
        return partner is not null && partner.PendingDeath is null && partner.Stage != LifeStage.Child &&
               partner.Needs.Hunger <= ctx.Config.Decision.ReproduceMaxHunger;
    }
}
