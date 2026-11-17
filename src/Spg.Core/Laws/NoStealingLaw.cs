using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>Food is shared fairly: a villager who wants to take extra must take a normal meal instead.</summary>
public sealed class NoStealingLaw : ILawRule
{
    /// <summary>This law's id, for code that implements or tests its particular effects.</summary>
    public static readonly LawId Key = new("NoStealing");

    public LawId Id => Key;

    public bool IsRelevant(SimContext ctx, Villager v) => v.Activity == Activity.StealFood;

    public void Obey(SimContext ctx, Villager v) => v.Activity = Activity.Eat;
}
