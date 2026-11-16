using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Judgment;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.World;

namespace Spg.Core.Systems;

/// <summary>
/// Prayers. At a steady pace a villager asks the god for a house, for food or for a law to be lifted; some truly
/// need it, some merely want it. This system raises prayers from the town's state and lets unanswered ones lapse
/// (the household loses happiness and faith). Granting is <see cref="Commands.GrantPetitionCommand"/>; smiting the
/// petitioner is a refusal (<see cref="RefuseSmitten"/>), and so is a real need left open when the god can no longer
/// answer (<see cref="CloseUnanswered"/>). A lost town does not pray.
/// </summary>
public sealed class PetitionSystem : ISimulationSystem
{
    private static readonly PetitionKind[] Kinds = Enum.GetValues<PetitionKind>();

    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var state = ctx.State;
        var cfg = ctx.Config.Petitions;
        if (state.IsLost)
        {
            CloseUnanswered(ctx);
            return;
        }

        CloseOld(ctx, cfg);

        state.NextPetitionTick ??= (long)Math.Round(cfg.FirstAfterYears * ctx.Clock.TicksPerYear);
        if (ctx.Tick < state.NextPetitionTick || state.Petitions.Count >= cfg.MaxOpen || state.Villagers.Count < cfg.MinPopulation)
        {
            return;
        }

        if (TryRaise(ctx, cfg))
        {
            var spread = 1 + (cfg.IntervalJitter * ((2 * ctx.Random.NextDouble()) - 1));
            state.NextPetitionTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.MeanIntervalYears * ctx.Clock.TicksPerYear * spread));
        }
        else
        {
            state.NextPetitionTick = ctx.Tick + Math.Max(1, (long)Math.Round(cfg.RetryDays * ctx.Clock.TicksPerDay));
        }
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
    /// The god smote <paramref name="petitioner"/> while their prayer was open. The prayer does not die unjudged with
    /// them: it counts as refused, exactly like one left to lapse – otherwise striking down whoever asks would be
    /// the cheapest way never to be found deaf.
    /// </summary>
    internal static void RefuseSmitten(SimContext ctx, Villager petitioner)
    {
        var open = ctx.State.Petitions;
        for (var i = open.Count - 1; i >= 0; i--)
        {
            var p = open[i];
            if (p.VillagerId != petitioner.Id)
            {
                continue;
            }

            open.RemoveAt(i);
            if (!CannotBeAnswered(ctx, p))
            {
                Refuse(ctx, p, petitioner, ctx.Config.Petitions.SmittenText);
            }
        }
    }

    /// <summary>
    /// The god can no longer answer – the town is lost, or THE RESET falls. A real need that was still open counts as
    /// refused (the Verdict hears of it; the household is past caring, so nothing else changes); an open whim is
    /// forgotten, and so is a prayer that could not have been granted anyway. Waiting out the clock is no way to
    /// leave a need off the record.
    /// </summary>
    internal static void CloseUnanswered(SimContext ctx)
    {
        var open = ctx.State.Petitions;
        if (open.Count == 0)
        {
            return;
        }

        var closing = open.ToList();
        open.Clear();
        foreach (var p in closing)
        {
            if (p.Deserved && ctx.FindVillager(p.VillagerId) is { } petitioner && !CannotBeAnswered(ctx, p))
            {
                ctx.Publish(new PetitionLapsed(ctx.Tick, p.Id, p.Kind, p.VillagerId, p.Deserved,
                    Text(ctx, ctx.Config.Petitions.UnansweredText, petitioner, p.Law)));
            }
        }
    }

    /// <summary>Drops prayers that can no longer be answered (unjudged) and lets the overdue ones lapse.</summary>
    private static void CloseOld(SimContext ctx, PetitionsConfig cfg)
    {
        var open = ctx.State.Petitions;
        for (var i = 0; i < open.Count; i++)
        {
            var p = open[i];
            var petitioner = ctx.FindVillager(p.VillagerId);
            var moot = petitioner is null || CannotBeAnswered(ctx, p);
            if (!moot && ctx.Tick < p.ExpiresTick)
            {
                continue;
            }

            open.RemoveAt(i--);
            if (moot)
            {
                continue;
            }

            var texts = p.Deserved ? cfg.Kind(p.Kind).Need : cfg.Kind(p.Kind).Whim;
            Refuse(ctx, p, petitioner!, texts.Lapsed);
        }
    }

    /// <summary>True when granting is no longer possible: the law is already gone, or no house can be raised.</summary>
    private static bool CannotBeAnswered(SimContext ctx, Petition p) =>
        (p.Law is { } law && !ctx.State.IsLawActive(law)) || (p.Kind == PetitionKind.House && !HasRoomForAHouse(ctx));

    /// <summary>An unanswered prayer: the household loses happiness and faith, and the Verdict hears of it.</summary>
    private static void Refuse(SimContext ctx, Petition p, Villager petitioner, string outcomeTemplate)
    {
        var cfg = ctx.Config.Petitions;
        TouchHousehold(ctx, petitioner,
            -(p.Deserved ? cfg.LapsedNeedHappinessLoss : cfg.LapsedWhimHappinessLoss),
            -(p.Deserved ? cfg.LapsedNeedFaithLoss : cfg.LapsedWhimFaithLoss));
        ctx.Publish(new PetitionLapsed(ctx.Tick, p.Id, p.Kind, p.VillagerId, p.Deserved, Text(ctx, outcomeTemplate, petitioner, p.Law)));
    }

    private static bool TryRaise(SimContext ctx, PetitionsConfig cfg)
    {
        var state = ctx.State;
        var needs = new List<Villager>[Kinds.Length];
        var whims = new List<Villager>[Kinds.Length];
        for (var k = 0; k < Kinds.Length; k++)
        {
            needs[k] = new List<Villager>();
            whims[k] = new List<Villager>();
        }

        var laws = state.ActiveLaws.Where(law => !state.Petitions.Any(p => p.Law == law)).ToList();
        var houseOpen = HasRoomForAHouse(ctx) && !state.Petitions.Any(p => p.Kind == PetitionKind.House);
        var occupancy = houseOpen ? HouseChoice.Occupancy(state) : null;
        foreach (var v in state.Villagers)
        {
            // Children do not pray, nobody prays twice at once, and neither does someone the god struck down this tick.
            if (v.Stage == LifeStage.Child || v.PendingDeath is not null || state.Petitions.Any(p => p.VillagerId == v.Id))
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

        // One kind among those somebody could ask for, by weight.
        var total = 0.0;
        foreach (var k in Kinds)
        {
            total += needs[(int)k].Count + whims[(int)k].Count > 0 ? cfg.Kind(k).Weight : 0;
        }

        if (total <= 0)
        {
            return false;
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
            return false;
        }

        var deserved = kindWhims.Count == 0 || (kindNeeds.Count > 0 && !ctx.Random.Chance(cfg.WhimChance));
        var pool = deserved ? kindNeeds : kindWhims;
        var petitioner = pool[ctx.Random.NextInt(pool.Count)];
        LawId? law = kind != PetitionKind.Repeal ? null
            : deserved ? laws[ctx.Random.NextInt(laws.Count)]
            : petitioner.LastLawBroken;

        var kindConfig = cfg.Kind(kind);
        var texts = deserved ? kindConfig.Need : kindConfig.Whim;
        var id = state.NextPetitionId++;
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
        };
        state.Petitions.Add(petition);
        ctx.Publish(new PetitionRaised(ctx.Tick, id, kind, petitioner.Id, petition.Title, petition.Speech));
        return true;
    }

    /// <summary>Divine Power a grant of this kind costs.</summary>
    private static double Cost(SimContext ctx, PetitionKind kind) => kind switch
    {
        PetitionKind.Food => ctx.Config.DivinePower.BlessCost,
        PetitionKind.House => ctx.Config.Petitions.HouseCost,
        _ => 0,
    };
}
