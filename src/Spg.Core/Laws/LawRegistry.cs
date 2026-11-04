using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>All known law rules, in a fixed order (the order matters for determinism).</summary>
public static class LawRegistry
{
    /// <summary>Every law, ordered by <see cref="LawId"/>.</summary>
    public static IReadOnlyList<ILawRule> All { get; } =
    [
        new LimitOfChildrenLaw(),
        new NoStealingLaw(),
        new RestDayLaw(),
        new WorshipLaw(),
    ];

    public static ILawRule Get(LawId id) => All.First(r => r.Id == id);
}
