using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>
/// The compliance rules the code knows, by law id. Which laws exist in a game, their order, names and numbers come
/// from <c>laws.definitions</c> in the config; this only supplies the behaviour for an id.
/// </summary>
public static class LawRegistry
{
    /// <summary>Every implemented rule.</summary>
    public static IReadOnlyList<ILawRule> Rules { get; } =
    [
        new LimitOfChildrenLaw(),
        new NoStealingLaw(),
        new RestDayLaw(),
        new WorshipLaw(),
    ];

    /// <summary>The rule for <paramref name="id"/>, or null if none is implemented.</summary>
    public static ILawRule? Find(LawId id)
    {
        foreach (var rule in Rules)
        {
            if (rule.Id == id)
            {
                return rule;
            }
        }

        return null;
    }

    /// <summary>The rule for <paramref name="id"/>; throws if none is implemented.</summary>
    public static ILawRule Get(LawId id) => Find(id) ?? throw new KeyNotFoundException($"No rule is implemented for law '{id}'.");
}
