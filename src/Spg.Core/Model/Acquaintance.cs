namespace Spg.Core.Model;

/// <summary>
/// Someone a villager keeps running into but isn't friends with yet. Kept in a short capped list and saved, so a
/// friendship that is half made survives a save.
/// </summary>
/// <param name="OtherId">The other villager.</param>
/// <param name="Affinity">0–1; at 1 it can become a friendship.</param>
/// <param name="MetAt">Where they were last together (the friendship's cause if it forms).</param>
public readonly record struct Acquaintance(int OtherId, double Affinity, TieCause MetAt);
