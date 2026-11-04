using Spg.Core.Model;

namespace Spg.Core.World;

/// <summary>
/// People who move house together: a couple or an independent adult, plus the dependent children living with
/// them. Rehousing moves whole households so families are never split.
/// </summary>
/// <param name="Members">Everyone who moves; the adult(s) first.</param>
/// <param name="IsCouple">True if the household is built around a couple.</param>
public sealed record Household(IReadOnlyList<Villager> Members, bool IsCouple);
