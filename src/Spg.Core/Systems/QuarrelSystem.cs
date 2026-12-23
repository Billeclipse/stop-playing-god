using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.World;

namespace Spg.Core.Systems;

/// <summary>
/// Grudges in daily life (docs/design-v0.3.md §B5 #4): at the hours the town looks who is together, someone who stands
/// close to the one they hold a grudge against may quarrel with them – and in a restless town a greedy one makes it a
/// fight, which leaves both with a grudge. Each morning it announces the feuds the last day began. Nobody is injured or killed. Runs after <see cref="TieSystem"/>.
/// </summary>
public sealed class QuarrelSystem : ISimulationSystem
{
    // Scratch, refilled on use: a fight adds grudges, so the meetings are collected first.
    private readonly List<(Villager Holder, Villager Target)> _met = new();

    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        if (ctx.Clock.IsStartOfDay(ctx.Tick))
        {
            FeudRules.AnnounceNew(ctx);
        }

        if (!TieSystem.IsSampleHour(ctx))
        {
            return;
        }

        _met.Clear();
        foreach (var v in ctx.State.Villagers)
        {
            foreach (var t in v.Ties)
            {
                if (t.Kind == TieKind.Grudge && ctx.FindVillager(t.OtherId) is { } target && Meet(ctx, v, target)
                    && ctx.Random.Chance(ctx.Config.Ties.Quarrel.ChancePerMeeting))
                {
                    _met.Add((v, target));
                }
            }
        }

        foreach (var (holder, target) in _met)
        {
            Quarrel(ctx, holder, target);
        }
    }

    /// <summary>Two people come to blows: both lose energy and happiness, and each holds it against the other.</summary>
    public static void Fight(SimContext ctx, Villager a, Villager b)
    {
        var cfg = ctx.Config.Ties.Quarrel;
        foreach (var v in (ReadOnlySpan<Villager>)[a, b])
        {
            v.Needs.Happiness = Math.Max(0, v.Needs.Happiness - cfg.FightHappinessLoss);
            v.Needs.Energy = Math.Max(0, v.Needs.Energy - cfg.FightEnergyLoss);
        }

        GrudgeRules.Take(ctx, a, b, TieCause.Fight);
        GrudgeRules.Take(ctx, b, a, TieCause.Fight);
        ctx.Publish(new Quarrelled(ctx.Tick, a.Id, b.Id, Fight: true));
    }

    private static void Quarrel(SimContext ctx, Villager holder, Villager target)
    {
        var cfg = ctx.Config.Ties.Quarrel;
        if (ctx.State.Chaos >= cfg.FightMinChaos && Math.Max(holder.Traits.Greed, target.Traits.Greed) >= cfg.FightMinGreed)
        {
            Fight(ctx, holder, target);
            return;
        }

        holder.Needs.Happiness = Math.Max(0, holder.Needs.Happiness - cfg.HappinessLoss);
        target.Needs.Happiness = Math.Max(0, target.Needs.Happiness - cfg.HappinessLoss);
        ctx.Publish(new Quarrelled(ctx.Tick, holder.Id, target.Id, Fight: false));
    }

    /// <summary>Awake, in the same place and within reach of each other.</summary>
    private static bool Meet(SimContext ctx, Villager a, Villager b) =>
        a.Activity != Activity.Sleep && b.Activity != Activity.Sleep
        && Math.Max(Math.Abs(a.Tile.X - b.Tile.X), Math.Abs(a.Tile.Y - b.Tile.Y)) <= ctx.Config.Ties.WitnessRange
        && TieSystem.PlaceOf(ctx, a) is { } place && TieSystem.PlaceOf(ctx, b) == place;
}
