using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Model;
using Spg.Core.World;

namespace Spg.Core.Demands;

/// <summary>
/// Strangers at the gate (docs/design-v0.2.md §2.3 #3). A few adults ask to settle. Welcoming them brings fresh blood
/// and feeds the spiral; turning them away may bring them back as raiders; left alone, the town lets half in if it is
/// generous and none if it is greedy. Conscience judges by the room the valley has: free plots and food a head.
/// </summary>
public sealed class StrangersKind : IDemandKind
{
    /// <inheritdoc />
    public string Id => Strangers.KindName;

    /// <inheritdoc />
    public double Weight(SimContext ctx) => ctx.Config.Demands.Strangers.Weight;

    /// <inheritdoc />
    public bool CanRaise(SimContext ctx)
    {
        var cfg = ctx.Config.Demands.Strangers;
        var state = ctx.State;
        return !state.IsLost && state.Villagers.Count >= cfg.MinPopulation
            && (state.LastStrangersTick is not { } last || ctx.Tick - last >= cfg.CooldownYears * ctx.Clock.TicksPerYear);
    }

    /// <inheritdoc />
    public Demand? Raise(SimContext ctx)
    {
        if (!CanRaise(ctx))
        {
            return null;
        }

        var cfg = ctx.Config.Demands.Strangers;
        var count = cfg.MinCount + ctx.Random.NextInt(cfg.MaxCount - cfg.MinCount + 1);
        var id = ctx.State.Demands.TakeId();
        ctx.State.LastStrangersTick = ctx.Tick;
        return new Strangers
        {
            Id = id,
            Count = count,
            RaisedTick = ctx.Tick,
            ExpiresTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.OpenYears * ctx.Clock.TicksPerYear)),
            Title = ReasonText.Format(cfg.Title, ("count", count)),
            Speech = ReasonText.Format(cfg.Speech[id % cfg.Speech.Count], ("count", count)),
            Options =
            [
                new DemandOption(Strangers.WelcomeOption, cfg.WelcomeLabel, 0, IsDefault: false, Choosable: true),
                new DemandOption(Strangers.TurnAwayOption, cfg.TurnAwayLabel, 0, IsDefault: false, Choosable: true),
                new DemandOption(Strangers.TownOption, cfg.TownLabel, 0, IsDefault: true, Choosable: true),
            ],
        };
    }

    /// <inheritdoc />
    public bool IsMoot(SimContext ctx, Demand demand) => false;

    /// <inheritdoc />
    public DemandResolution? Apply(SimContext ctx, Demand demand, DemandOption option, bool silent)
    {
        var strangers = (Strangers)demand;
        var cfg = ctx.Config.Demands.Strangers;
        var plots = DemandFacts.FreePlots(ctx);
        var room = plots >= cfg.RoomMinPlots && DemandFacts.FoodPerHead(ctx.State) >= cfg.RoomMinFoodPerHead;
        switch (option.Id)
        {
            case Strangers.WelcomeOption:
                Settle(ctx, strangers.Count);
                return new DemandResolution(option.Id, room ? DemandJudgment.Right : plots == 0 ? DemandJudgment.Wrong : DemandJudgment.Neutral,
                    ReasonText.Format(cfg.WelcomedText, ("count", strangers.Count)));
            case Strangers.TurnAwayOption:
                MaybeRaid(ctx, cfg);
                return new DemandResolution(option.Id, room ? DemandJudgment.Wrong : DemandJudgment.Neutral, cfg.TurnedAwayText);
            default:
                var generous = ctx.State.Villagers.Count > 0 && ctx.State.Villagers.Average(v => v.Traits.Greed) < cfg.TownWelcomesBelowGreed;
                var settle = generous ? strangers.Count / 2 : 0;
                Settle(ctx, settle);
                MaybeRaid(ctx, cfg);
                return new DemandResolution(option.Id, DemandJudgment.Neutral,
                    settle > 0 ? ReasonText.Format(cfg.TownHalfText, ("count", settle)) : cfg.TownNoneText);
        }
    }

    /// <inheritdoc />
    public void CloseUnanswered(SimContext ctx, Demand demand)
    {
        // Strangers at a dying town's gate simply walk on; nobody is judged for it.
    }

    /// <inheritdoc />
    public DemandResolution? OnSubjectSmitten(SimContext ctx, Demand demand, Villager subject) => null;

    /// <summary>Unrelated adults with fresh traits move in, each into the house with the most room (as wanderers do).</summary>
    private static void Settle(SimContext ctx, int count)
    {
        var cfg = ctx.Config.Immigration;
        for (var i = 0; i < count; i++)
        {
            var sex = ctx.Random.Chance(0.5) ? Sex.Female : Sex.Male;
            var ageHours = ctx.Clock.YearsToHours(ctx.Random.Range(cfg.MinAgeYears, cfg.MaxAgeYears));
            var home = HouseChoice.ForNewcomer(ctx.State, HouseChoice.Occupancy(ctx.State));
            var gate = new TilePos(ctx.Random.Chance(0.5) ? 0 : ctx.Layout.Width - 1, ctx.Random.NextInt(ctx.Layout.Height));
            var stranger = ctx.Factory.CreateFounder(ctx.State, sex, ageHours, home?.Id ?? 0, gate);
            stranger.HomeId = home?.Id;
            ctx.AddVillager(stranger);
            ctx.Publish(new VillagerArrived(ctx.Tick, stranger.Id, Invited: true));
        }
    }

    /// <summary>Strangers sent away may come back for what they were refused.</summary>
    private static void MaybeRaid(SimContext ctx, StrangersConfig cfg)
    {
        if (ctx.Random.Chance(cfg.RaidChance))
        {
            ctx.State.Echoes.Add(new ScheduledEcho
            {
                Tick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.RaidAfterYears * ctx.Clock.TicksPerYear)),
                Kind = ScheduledEcho.Raid,
            });
        }
    }
}
