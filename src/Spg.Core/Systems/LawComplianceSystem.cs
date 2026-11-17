using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Randomness;

namespace Spg.Core.Systems;

/// <summary>
/// For every villager and every active law that has an opinion on what they intend to do, roll obey/break.
/// Obeying rewrites the intention; breaking lets it happen, emits <see cref="LawBroken"/> and feeds chaos.
/// Runs between the decision and activity systems (see decisions log D8).
/// </summary>
public sealed class LawComplianceSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var state = ctx.State;
        if (ctx.Clock.IsStartOfDay(ctx.Tick))
        {
            state.LawChangePressure *= 1 - ctx.Config.Laws.ChangePressureDecayPerDay;
        }

        if (state.ActiveLaws.Count == 0)
        {
            return;
        }

        var active = ctx.Config.Laws.Definitions.Where(d => state.IsLawActive(d.Id)).Select(d => (Rule: LawRegistry.Get(d.Id), d.BreakChance)).ToList();
        foreach (var v in state.Villagers)
        {
            foreach (var (rule, weights) in active)
            {
                if (rule.ApplyStandingDecision(ctx, v) || !rule.IsRelevant(ctx, v))
                {
                    continue;
                }

                var chance = BreakChanceModel.Compute(ctx, v, weights);
                if (ctx.Random.Chance(chance))
                {
                    RecordBreak(ctx, v, rule.Id);
                    rule.OnBroken(ctx, v);
                    ctx.Publish(new LawBroken(ctx.Tick, v.Id, rule.Id));
                }
                else
                {
                    rule.Obey(ctx, v);
                }
            }
        }
    }

    /// <summary>
    /// Everything a law break leaves behind: the villager's record (count, last law, when, how hungry they were – a
    /// trial's deciding facts) and the town's break pressure. Shared with echoes, where a pardoned culprit breaks the
    /// same law again. The caller publishes <see cref="LawBroken"/>.
    /// </summary>
    public static void RecordBreak(SimContext ctx, Villager v, LawId law)
    {
        var state = ctx.State;
        v.LawsBroken++;
        v.LastLawBroken = law;
        if (!v.LawsBrokenKinds.Contains(law))
        {
            v.LawsBrokenKinds.Add(law);
            v.LawsBrokenKinds.Sort();
        }

        v.LastLawBrokenTick = ctx.Tick;
        v.LastBreakHunger = v.Needs.Hunger;
        var keep = BreakMemoryYears * ctx.Clock.TicksPerYear;
        v.RecentBreakTicks.RemoveAll(t => ctx.Tick - t > keep);
        v.RecentBreakTicks.Add(ctx.Tick);
        state.Stats.LawsBroken++;
        state.LawBreakPressure += 1;
    }

    /// <summary>How long <see cref="Villager.RecentBreakTicks"/> remembers – longer than any trial's year plus its countdown.</summary>
    private const int BreakMemoryYears = 4;
}
