namespace Spg.Core.Model;

/// <summary>
/// One villager's bond to another – what makes the town people instead of a crowd. Friendships are mutual: both hold a
/// tie to each other. A value type so the daily update of a full town allocates nothing.
/// </summary>
/// <param name="OtherId">The other villager.</param>
/// <param name="Kind">Friend or grudge.</param>
/// <param name="Strength">0–1; a new tie starts at 1 and wears down to 0, where it ends. Company restores a friendship, a new offence a grudge.</param>
/// <param name="SinceTick">When it began; a refreshed grudge keeps it, so a feud knows who was wronged first.</param>
/// <param name="Cause">Why it began.</param>
public readonly record struct Tie(int OtherId, TieKind Kind, double Strength, long SinceTick, TieCause Cause);
