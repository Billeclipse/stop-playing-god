namespace Spg.Core.Model;

/// <summary>
/// A passing change of a villager's traits. It remembers exactly what it still owes, so wearing off gives back what it
/// took and nothing else: faith gained meanwhile stays.
/// </summary>
/// <param name="Kind">Resentment or fear.</param>
/// <param name="AboutId">The dead, or the villager who stands for the other family in a feud.</param>
/// <param name="AboutName">Kept because the dead leave the town's state.</param>
/// <param name="DaysLeft">Days until it is gone; each gives back an equal part.</param>
/// <param name="FaithOwed">Faith still to give back.</param>
/// <param name="ObedienceOwed">Obedience still to give back (negative for fear, which raised it).</param>
public sealed record Feeling(FeelingKind Kind, int AboutId, string AboutName, int DaysLeft, double FaithOwed, double ObedienceOwed);
