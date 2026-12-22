namespace Spg.Core.Model;

/// <summary>
/// One villager's bond to another – what makes the town people instead of a crowd. Friendships are mutual: both hold a
/// tie to each other. A value type so the daily update of a full town allocates nothing.
/// </summary>
/// <param name="OtherId">The other villager.</param>
/// <param name="Kind">Friend or grudge.</param>
/// <param name="Strength">0–1; a new friendship starts at 1, time apart wears it down to 0, where it ends.</param>
/// <param name="SinceTick">When it began.</param>
/// <param name="Cause">Why it began.</param>
public readonly record struct Tie(int OtherId, TieKind Kind, double Strength, long SinceTick, TieCause Cause);
