namespace Spg.Core.Model;

/// <summary>
/// One loss a villager is still mourning. It carries the name because the dead leave the town's state, and the inspector
/// must still say who is mourned.
/// </summary>
public sealed record Grief(int DeadId, string DeadName, Bond Bond, long SinceTick, long UntilHour);
