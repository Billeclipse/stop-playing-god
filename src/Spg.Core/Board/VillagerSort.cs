namespace Spg.Core.Board;

/// <summary>Orders of the villager board. The order itself is a Core rule so every host shows the same list.</summary>
public enum VillagerSort
{
    /// <summary>Most laws broken first, then whoever broke one most recently, then by id.</summary>
    MostLawsBroken,

    /// <summary>Unhappiest first, then by id.</summary>
    LeastHappy,

    /// <summary>Oldest first, then by id.</summary>
    Oldest,
}
