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
                    v.LawsBroken++;
                    v.LastLawBroken = rule.Id;
                    if (!v.LawsBrokenKinds.Contains(rule.Id))
                    {
                        v.LawsBrokenKinds.Add(rule.Id);
                        v.LawsBrokenKinds.Sort();
                    }

                    v.LastLawBrokenTick = ctx.Tick;
                    state.Stats.LawsBroken++;
                    state.LawBreakPressure += 1;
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
}
