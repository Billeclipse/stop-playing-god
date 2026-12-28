using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.World;

namespace Spg.Core.Demands;

/// <summary>
/// Prayers, the first kind of demand. A villager asks the god for a house, for food or for a law to be lifted; some
/// truly need it, some merely want it. Granting is the card's one button (a house finished at once, a Bless on their
/// home, a Decree lifting the law); the default is no answer, and an unanswered prayer lapses (the household loses
/// happiness and faith). Smiting the petitioner is a refusal, and so is a real need left open when the god can no
/// longer answer. Judged by Listening, not Conscience.
/// </summary>
public sealed class PrayerKind : IDemandKind
{
    private static readonly PetitionKind[] Kinds = Enum.GetValues<PetitionKind>();

    /// <inheritdoc />
    public string Id => Petition.KindName;

    /// <inheritdoc />
    public bool IsMoot(SimContext ctx, Demand demand) =>
        ctx.FindVillager(((Petition)demand).VillagerId) is null || CannotBeAnswered(ctx, (Petition)demand);

    /// <inheritdoc />
    public DemandResolution? Apply(SimContext ctx, Demand demand, DemandOption option, bool silent)
    {
        var p = (Petition)demand;
        var petitioner = ctx.FindVillager(p.VillagerId);
        if (option.Id != Petition.GrantOption)
        {
            // Nobody answered: the prayer lapses.
            var lapsed = string.Empty;
            if (petitioner is not null)
            {
                var kind = ctx.Config.Demands.Prayer.Kind(p.Kind);
                lapsed = Refuse(ctx, p, petitioner, (p.Deserved ? kind.Need : kind.Whim).Lapsed);
            }

            return new DemandResolution(option.Id, DemandJudgment.None, lapsed);
        }

        if (petitioner is null)
        {
            ctx.Publish(new CommandRejected(ctx.Tick, nameof(AnswerDemandCommand), "That prayer has passed."));
            return null;
        }

        return Grant(ctx, p, petitioner) is { } granted ? new DemandResolution(option.Id, DemandJudgment.None, granted) : null;
    }

    /// <summary>
    /// The god can no longer answer – the town is lost, or THE RESET falls. A real need that was still open counts as
    /// refused (the Verdict hears of it; the household is past caring, so nothing else changes); an open whim is
    /// forgotten, and so is a prayer that could not have been granted anyway. Waiting out the clock is no way to
    /// leave a need off the record.
    /// </summary>
    public void CloseUnanswered(SimContext ctx, Demand demand)
    {
        var p = (Petition)demand;
        if (p.Deserved && ctx.FindVillager(p.VillagerId) is { } petitioner && !CannotBeAnswered(ctx, p))
        {
            ctx.Publish(new PetitionLapsed(ctx.Tick, p.Id, p.Kind, p.VillagerId, p.Deserved,
                Text(ctx, ctx.Config.Demands.Prayer.UnansweredText, petitioner, p.Law)));
        }
    }

    /// <summary>
    /// The god smote the petitioner while their prayer was open. The prayer does not die unjudged with them: it counts
    /// as refused, exactly like one left to lapse – otherwise striking down whoever asks would be the cheapest way never
    /// to be found deaf.
    /// </summary>
    public DemandResolution? OnSubjectSmitten(SimContext ctx, Demand demand, Villager subject)
    {
        var p = (Petition)demand;
        if (CannotBeAnswered(ctx, p))
        {
            return null;
        }

        return new DemandResolution(Petition.UnansweredOption, DemandJudgment.None, Refuse(ctx, p, subject, ctx.Config.Demands.Prayer.SmittenText));
    }

    /// <summary>True while a house could still be raised: a site is open or a plot is free.</summary>
    internal static bool HasRoomForAHouse(SimContext ctx) =>
        ctx.State.Construction is not null || ctx.Layout.FreePlot(ctx.State) is not null;

    /// <summary>Changes happiness and faith of everyone living with <paramref name="petitioner"/> (or of them alone if homeless).</summary>
    internal static void TouchHousehold(SimContext ctx, Villager petitioner, double happiness, double faith)
    {
        foreach (var v in ctx.State.Villagers)
        {
            if (v == petitioner || (petitioner.HomeId is not null && v.HomeId == petitioner.HomeId))
            {
                v.Needs.Happiness = Math.Clamp(v.Needs.Happiness + happiness, 0, 100);
                v.Traits.Faith = Math.Clamp(v.Traits.Faith + faith, 0, 1);
            }
        }
    }

    /// <summary>Fills a prayer text template with the petitioner's facts as they are now.</summary>
    internal static string Text(SimContext ctx, string template, Villager petitioner, LawId? law)
    {
        var home = ctx.FindHouse(petitioner.HomeId);
        var residents = home is null ? 1 : ctx.State.Villagers.Count(v => v.HomeId == home.Id);
        return ReasonText.Format(template,
            ("name", petitioner.FullName),
            ("law", law is { } id ? ctx.Config.Laws.Get(id).Name : string.Empty),
            ("hunger", (int)Math.Round(petitioner.Needs.Hunger)),
            ("happiness", (int)Math.Round(petitioner.Needs.Happiness)),
            ("residents", residents),
            ("capacity", home?.Capacity ?? ctx.Config.Work.HouseCapacity));
    }

    /// <summary>
    /// Grants the prayer: a house prayer finishes the next house at once and the petitioner's household moves in, a
    /// food prayer is a Bless on the petitioner's home, a repeal prayer is a Decree lifting the law. Each is recorded as
    /// that act, marked as asked for, so the Verdict sees a granted prayer exactly as it sees the same act done unasked
    /// – plus how the god listened. Returns the feed line, or null (with a rejection published) when it cannot be done now.
    /// </summary>
    private static string? Grant(SimContext ctx, Petition petition, Villager petitioner)
    {
        switch (petition.Kind)
        {
            case PetitionKind.House:
                if (!HasRoomForAHouse(ctx))
                {
                    ctx.Publish(new CommandRejected(ctx.Tick, nameof(AnswerDemandCommand), "The valley is full – there is nowhere to raise a house."));
                    return null;
                }

                if (!ctx.TrySpendPower(petition.Cost, nameof(AnswerDemandCommand)))
                {
                    return null;
                }

                // The god does the builders' work: whatever is left of the next house is done now – and it is the
                // petitioner's. (Left to the morning's rehousing it went to whoever was most crowded.)
                if (ActivitySystem.Build(ctx, ctx.Config.Work.HouseCost) is { } raised)
                {
                    RehousingSystem.MoveHousehold(ctx, petitioner, raised);
                }

                break;
            case PetitionKind.Food:
                if (!ctx.TrySpendPower(petition.Cost, nameof(AnswerDemandCommand)))
                {
                    return null;
                }

                BlessCommand.Give(ctx, ctx.FindHouse(petitioner.HomeId)?.Tile ?? petitioner.Tile, asked: true);
                break;
            default:
                if (petition.Law is not { } law || !SetLawCommand.Change(ctx, law, enabled: false, asked: true))
                {
                    return null;
                }

                break;
        }

        var cfg = ctx.Config.Demands.Prayer;
        TouchHousehold(ctx, petitioner, cfg.GrantedHappiness, cfg.GrantedFaith);
        var texts = petition.Deserved ? cfg.Kind(petition.Kind).Need : cfg.Kind(petition.Kind).Whim;
        var outcome = Text(ctx, texts.Granted, petitioner, petition.Law);
        ctx.Publish(new PetitionGranted(ctx.Tick, petition.Id, petition.Kind, petition.VillagerId, petition.Deserved, outcome));
        return outcome;
    }

    /// <summary>True when granting is no longer possible: the law is already gone, or no house can be raised.</summary>
    private static bool CannotBeAnswered(SimContext ctx, Petition p) =>
        (p.Law is { } law && !ctx.State.IsLawActive(law)) || (p.Kind == PetitionKind.House && !HasRoomForAHouse(ctx));

    /// <summary>An unanswered prayer: the household loses happiness and faith, and the Verdict hears of it. Returns the feed line.</summary>
    private static string Refuse(SimContext ctx, Petition p, Villager petitioner, string outcomeTemplate)
    {
        var cfg = ctx.Config.Demands.Prayer;
        TouchHousehold(ctx, petitioner,
            -(p.Deserved ? cfg.LapsedNeedHappinessLoss : cfg.LapsedWhimHappinessLoss),
            -(p.Deserved ? cfg.LapsedNeedFaithLoss : cfg.LapsedWhimFaithLoss));
        var outcome = Text(ctx, outcomeTemplate, petitioner, p.Law);
        ctx.Publish(new PetitionLapsed(ctx.Tick, p.Id, p.Kind, p.VillagerId, p.Deserved, outcome));
        return outcome;
    }

    /// <inheritdoc />
    public double Weight(SimContext ctx) => ctx.Config.Demands.Prayer.Weight;

    /// <inheritdoc />
    public bool CanRaise(SimContext ctx)
    {
        var (needs, whims, _) = Candidates(ctx);
        foreach (var k in Kinds)
        {
            if (needs[(int)k].Count + whims[(int)k].Count > 0 && ctx.Config.Demands.Prayer.Kind(k).Weight > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <inheritdoc />
    public Demand? Raise(SimContext ctx)
    {
        var cfg = ctx.Config.Demands.Prayer;
        var state = ctx.State;
        var (needs, whims, laws) = Candidates(ctx);

        // One kind among those somebody could ask for, by weight.
        var total = 0.0;
        foreach (var k in Kinds)
        {
            total += needs[(int)k].Count + whims[(int)k].Count > 0 ? cfg.Kind(k).Weight : 0;
        }

        if (total <= 0)
        {
            return null;
        }

        var roll = ctx.Random.NextDouble() * total;
        var kind = Kinds[^1];
        foreach (var k in Kinds)
        {
            var weight = needs[(int)k].Count + whims[(int)k].Count > 0 ? cfg.Kind(k).Weight : 0;
            if (weight > 0 && roll < weight)
            {
                kind = k;
                break;
            }

            roll -= weight;
        }

        var kindNeeds = needs[(int)kind];
        var kindWhims = whims[(int)kind];
        if (kindNeeds.Count + kindWhims.Count == 0)
        {
            return null;
        }

        var deserved = kindWhims.Count == 0 || (kindNeeds.Count > 0 && !ctx.Random.Chance(cfg.WhimChance));
        var pool = deserved ? kindNeeds : kindWhims;
        var petitioner = pool[ctx.Random.NextInt(pool.Count)];
        LawId? law = kind != PetitionKind.Repeal ? null
            : deserved ? laws[ctx.Random.NextInt(laws.Count)]
            : petitioner.LastLawBroken;

        var kindConfig = cfg.Kind(kind);
        var texts = deserved ? kindConfig.Need : kindConfig.Whim;
        var home = DemandFacts.Home(ctx, petitioner);
        var id = state.Demands.TakeId();
        var petition = new Petition
        {
            Id = id,
            Kind = kind,
            VillagerId = petitioner.Id,
            Law = law,
            Deserved = deserved,
            RaisedTick = ctx.Tick,
            ExpiresTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.OpenYears * ctx.Clock.TicksPerYear)),
            Cost = Cost(ctx, kind),
            Title = Text(ctx, kindConfig.Title, petitioner, law),
            Speech = Text(ctx, texts.Speech[id % texts.Speech.Count], petitioner, law),
            Detail = Text(ctx, texts.Detail, petitioner, law),
            Hunger = petitioner.Needs.Hunger,
            HomeResidents = home?.Residents ?? 0,
            HomeCapacity = home?.Capacity ?? 0,
            BrokeLawLately = RecentBreak.Of(petitioner, ctx.Clock, ctx.Config.DivinePower, ctx.Tick),
            Options =
            [
                new DemandOption(Petition.GrantOption, cfg.GrantLabel, Cost(ctx, kind), IsDefault: false, Choosable: true),
                new DemandOption(Petition.UnansweredOption, string.Empty, 0, IsDefault: true, Choosable: false),
            ],
        };
        ctx.Publish(new PetitionRaised(ctx.Tick, id, kind, petitioner.Id, petition.Title, petition.Speech));
        return petition;
    }

    /// <summary>Who could pray for what now, as needs and whims per kind, and the laws a repeal could still name.</summary>
    private static (List<Villager>[] Needs, List<Villager>[] Whims, List<LawId> Laws) Candidates(SimContext ctx)
    {
        var cfg = ctx.Config.Demands.Prayer;
        var state = ctx.State;
        var needs = new List<Villager>[Kinds.Length];
        var whims = new List<Villager>[Kinds.Length];
        for (var k = 0; k < Kinds.Length; k++)
        {
            needs[k] = new List<Villager>();
            whims[k] = new List<Villager>();
        }

        var laws = state.ActiveLaws.Where(law => !state.Demands.Any<Petition>(p => p.Law == law)).ToList();
        var houseOpen = HasRoomForAHouse(ctx) && !state.Demands.Any<Petition>(p => p.Kind == PetitionKind.House);
        var occupancy = houseOpen ? HouseChoice.Occupancy(state) : null;
        foreach (var v in state.Villagers)
        {
            // Children do not pray, nobody prays while another demand about them is open, and neither does someone the god struck down this tick.
            if (v.Stage == LifeStage.Child || v.PendingDeath is not null || state.Demands.Any<Demand>(d => d.SubjectId == v.Id))
            {
                continue;
            }

            if (occupancy is not null && ctx.FindHouse(v.HomeId) is { } home)
            {
                if (occupancy[home.Id] > home.Capacity)
                {
                    needs[(int)PetitionKind.House].Add(v);
                }
                else if (v.Traits.Greed >= cfg.HouseWhimMinGreed)
                {
                    whims[(int)PetitionKind.House].Add(v);
                }
            }

            if (v.Needs.Hunger >= cfg.FoodNeedMinHunger)
            {
                needs[(int)PetitionKind.Food].Add(v);
            }
            else if (v.Traits.Greed >= cfg.FoodWhimMinGreed)
            {
                whims[(int)PetitionKind.Food].Add(v);
            }

            if (laws.Count == 0)
            {
                continue;
            }

            if (RecentBreak.Of(v, ctx.Clock, ctx.Config.DivinePower, ctx.Tick))
            {
                if (v.LastLawBroken is { } broken && laws.Contains(broken))
                {
                    whims[(int)PetitionKind.Repeal].Add(v);
                }
            }
            else if (v.Needs.Happiness < cfg.RepealNeedMaxHappiness)
            {
                needs[(int)PetitionKind.Repeal].Add(v);
            }
        }

        return (needs, whims, laws);
    }

    /// <summary>Divine Power a grant of this kind costs.</summary>
    private static double Cost(SimContext ctx, PetitionKind kind) => kind switch
    {
        PetitionKind.Food => ctx.Config.DivinePower.BlessCost,
        PetitionKind.House => ctx.Config.Demands.Prayer.HouseCost,
        _ => 0,
    };
}
