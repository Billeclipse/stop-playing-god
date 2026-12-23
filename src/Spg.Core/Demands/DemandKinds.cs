using Spg.Core.Model;

namespace Spg.Core.Demands;

/// <summary>
/// The demand kinds of this game, in a fixed order (the order is part of the rules: it is the order kinds are offered
/// to the cadence's weighted pick). Kinds are stateless, so one shared instance each is safe.
/// </summary>
public static class DemandKinds
{
    /// <summary>Every kind, in rule order.</summary>
    public static IReadOnlyList<IDemandKind> All { get; } = [new PrayerKind(), new TrialKind(), new StrangersKind(), new ConfessionKind(), new FeudKind(), new RingleaderKind(), new ProphetKind()];

    /// <summary>The kind registered under <paramref name="id"/>.</summary>
    public static IDemandKind Get(string id)
    {
        foreach (var kind in All)
        {
            if (kind.Id == id)
            {
                return kind;
            }
        }

        throw new ArgumentException($"Unknown demand kind '{id}'.", nameof(id));
    }

    /// <summary>The kind whose rules govern <paramref name="demand"/>.</summary>
    public static IDemandKind Of(Demand demand) => Get(demand.KindId);
}
