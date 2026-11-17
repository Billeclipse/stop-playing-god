using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>
/// Consequences that come back (docs/design-v0.2.md: echoes): an answer given years ago returns as an event – a
/// pardoned thief breaks the law again, strangers who were sent away come back as raiders. Fires every
/// <see cref="ScheduledEcho"/> whose tick has come, in the order they were scheduled. A lost town has worse to fear.
/// </summary>
public sealed class EchoSystem : ISimulationSystem
{
    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var echoes = ctx.State.Echoes;
        if (ctx.State.IsLost)
        {
            echoes.Clear();
            return;
        }

        for (var i = 0; i < echoes.Count; i++)
        {
            if (echoes[i].Tick > ctx.Tick)
            {
                continue;
            }

            var echo = echoes[i];
            echoes.RemoveAt(i--);
            Fire(ctx, echo);
        }
    }

    private static void Fire(SimContext ctx, ScheduledEcho echo)
    {
        switch (echo.Kind)
        {
            case ScheduledEcho.Reoffend:
                // The law may be gone, or the culprit: then the echo fades unheard.
                if (ctx.FindVillager(echo.VillagerId) is { PendingDeath: null } culprit && echo.Law is { } law && ctx.State.IsLawActive(law))
                {
                    LawComplianceSystem.RecordBreak(ctx, culprit, law);
                    ctx.Publish(new LawBroken(ctx.Tick, culprit.Id, law));
                    ctx.Publish(new EchoFired(ctx.Tick, echo.Kind, culprit.Id, ReasonText.Format(ctx.Config.Demands.Trial.ReoffendText,
                        ("name", culprit.FullName), ("law", ctx.Config.Laws.Get(law).Name))));
                }

                break;
            case ScheduledEcho.Raid:
                var cfg = ctx.Config.Demands.Strangers;
                ctx.State.Food -= ctx.State.Food * cfg.RaidFoodLoss;
                ctx.Publish(new EchoFired(ctx.Tick, echo.Kind, null, cfg.RaidText));
                if (ctx.Random.Chance(cfg.RaidRiotChance))
                {
                    ChaosEventSystem.Riot(ctx, ctx.Config.Chaos.Riot, 1);
                }

                break;
        }
    }
}
