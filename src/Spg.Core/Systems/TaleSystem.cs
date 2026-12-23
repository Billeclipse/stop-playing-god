using Spg.Core.Demands;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.World;

namespace Spg.Core.Systems;

/// <summary>
/// Witnesses and gossip (docs/design-v0.3.md §B5 #3). Whoever is awake near a theft, a violent death or a ruling saw it, and
/// tells their friends the next day; a listener is moved less than a witness and tells nobody. Runs after the activity
/// system, when thieves stand at the stockpile; deaths and rulings are reported by the commands and cards that cause them.
/// </summary>
public sealed class TaleSystem : ISimulationSystem
{
    // Scratch, refilled on use: nothing here outlives a tick.
    private readonly List<Villager> _thieves = new();
    private readonly List<Villager> _near = new();

    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        if (ctx.Clock.CoversHour(ctx.Tick, ctx.Config.Ties.SampleHours[0]))
        {
            TellTales(ctx);
        }

        if (ctx.State.IsLawActive(NoStealingLaw.Key))
        {
            SeeThefts(ctx);
        }
    }

    /// <summary>
    /// <paramref name="victim"/> is being killed by the god or a mob: those who love them resent it, wherever they are;
    /// strangers who see it are afraid. Called while the victim still stands where it happens.
    /// </summary>
    public static void OnViolentDeath(SimContext ctx, Villager victim)
    {
        var witnesses = new List<int>();
        foreach (var v in ctx.State.Villagers)
        {
            if (v == victim || v.PendingDeath is not null)
            {
                continue;
            }

            var saw = Sees(ctx, v, victim.Tile);
            if (IsFriend(v, victim.Id) || FamilyRules.AreKin(v, victim))
            {
                FeelingSystem.Resent(ctx, v, victim.Id, victim.FullName, 1);
            }
            else if (saw)
            {
                FeelingSystem.Frighten(ctx, v, victim.Id, victim.FullName, 1);
            }

            if (saw)
            {
                witnesses.Add(v.Id);
            }
        }

        Remember(ctx, TaleKind.Death, victim, witnesses);
    }

    /// <summary>A trial ended and the accused lives: the neighbours saw it, but only a pardon is worth telling.</summary>
    public static void OnRuling(SimContext ctx, Villager accused, bool pardoned)
    {
        var witnesses = new List<int>();
        foreach (var v in ctx.State.Villagers)
        {
            if (v != accused && v.PendingDeath is null && Sees(ctx, v, accused.Tile))
            {
                witnesses.Add(v.Id);
            }
        }

        if (pardoned)
        {
            Remember(ctx, TaleKind.Pardon, accused, witnesses);
        }
        else if (witnesses.Count > 0)
        {
            ctx.Publish(new ActWitnessed(ctx.Tick, accused.Id, witnesses));
        }
    }

    /// <summary>The god forgave <paramref name="confessor"/>, who will tell their friends.</summary>
    public static void OnAbsolved(SimContext ctx, Villager confessor) =>
        ctx.State.Tales.Add(new Tale(TaleKind.Mercy, confessor.Id, confessor.FullName, ctx.Tick, [confessor.Id]));

    private static void Remember(SimContext ctx, TaleKind kind, Villager subject, List<int> witnesses)
    {
        if (witnesses.Count > 0)
        {
            ctx.State.Tales.Add(new Tale(kind, subject.Id, subject.FullName, ctx.Tick, witnesses));
            ctx.Publish(new ActWitnessed(ctx.Tick, subject.Id, witnesses));
        }
    }

    private static bool Sees(SimContext ctx, Villager v, TilePos tile) =>
        v.Activity != Activity.Sleep && Distance(v.Tile, tile) <= ctx.Config.Ties.WitnessRange;

    private static int Distance(TilePos a, TilePos b) => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));

    /// <summary>
    /// This hour's thieves. They all stand at the stockpile, so one pass finds everyone who could have seen any of them,
    /// and each theft is compared with those few only.
    /// </summary>
    private void SeeThefts(SimContext ctx)
    {
        _thieves.Clear();
        foreach (var v in ctx.State.Villagers)
        {
            if (v.Activity == Activity.StealFood)
            {
                _thieves.Add(v);
            }
        }

        if (_thieves.Count == 0)
        {
            return;
        }

        _near.Clear();
        var reach = ctx.Config.Ties.WitnessRange + ctx.Config.Layout.GatheringSpread;
        foreach (var v in ctx.State.Villagers)
        {
            if (v.Activity != Activity.Sleep && v.PendingDeath is null && Distance(v.Tile, ctx.Layout.Stockpile) <= reach)
            {
                _near.Add(v);
            }
        }

        foreach (var thief in _thieves)
        {
            var witnesses = new List<int>();
            Villager? friend = null;
            var chance = TheftGrudgeChance(ctx, thief);
            foreach (var v in _near)
            {
                if (v != thief && Distance(v.Tile, thief.Tile) <= ctx.Config.Ties.WitnessRange)
                {
                    witnesses.Add(v.Id);
                    friend ??= IsFriend(thief, v.Id) ? v : null;
                    TakeToHeart(ctx, v, thief, TieCause.WitnessedTheft, chance);
                }
            }

            if (friend is not null)
            {
                // The hunger the law judged them by: the meal has already been eaten.
                thief.SeenTheft = new SeenTheft(ctx.Tick, friend.Id, thief.LastBreakHunger ?? 0);
            }

            Remember(ctx, TaleKind.Theft, thief, witnesses);
        }
    }

    /// <summary>The next morning, when people first meet: every witness tells their friends, and the tale is over.</summary>
    private static void TellTales(SimContext ctx)
    {
        var today = ctx.Tick - (ctx.Tick % ctx.Clock.TicksPerDay);
        var tales = ctx.State.Tales;
        for (var i = 0; i < tales.Count; i++)
        {
            if (tales[i].Tick >= today)
            {
                continue; // that is for tomorrow
            }

            var told = Tell(ctx, tales[i]);
            if (told.Count > 0)
            {
                ctx.Publish(new TaleSpread(ctx.Tick, tales[i].Kind, tales[i].SubjectId, tales[i].SubjectName, told));
            }
        }

        tales.RemoveAll(t => t.Tick < today);
    }

    private static List<Telling> Tell(SimContext ctx, Tale tale)
    {
        var told = new List<Telling>();
        var subject = ctx.FindVillager(tale.SubjectId);
        if (tale.Kind == TaleKind.Theft && subject is null)
        {
            return told;
        }

        var knows = new HashSet<int>(tale.TellerIds) { tale.SubjectId };
        var chance = tale.Kind == TaleKind.Theft ? TheftGrudgeChance(ctx, subject!) * ctx.Config.Ties.HearsayShare : 0;
        if (tale.Kind == TaleKind.Death)
        {
            // Those who loved the dead speak first, so a friend of both kinds of witness hears the worse of it.
            TellFrom(resentful: true);
            TellFrom(resentful: false);
        }
        else
        {
            TellFrom(resentful: null);
        }

        return told;

        void TellFrom(bool? resentful)
        {
            foreach (var id in tale.TellerIds)
            {
                if (ctx.FindVillager(id) is not { } teller
                    || (resentful is { } wanted && (FeelingSystem.About(teller, tale.SubjectId) == FeelingKind.Resentment) != wanted))
                {
                    continue;
                }

                foreach (var tie in teller.Ties)
                {
                    if (tie.Kind == TieKind.Friend && ctx.FindVillager(tie.OtherId) is { } listener
                        && (tale.Kind != TaleKind.Theft || CanTakeToHeart(ctx, listener, subject!)) && knows.Add(listener.Id)
                        && Hear(ctx, tale, subject, listener, chance, resentful == true))
                    {
                        told.Add(new Telling(teller.Id, listener.Id));
                    }
                }
            }
        }
    }

    /// <summary>What hearing a tale does to someone who was not there. True if it moved them.</summary>
    private static bool Hear(SimContext ctx, Tale tale, Villager? subject, Villager listener, double grudgeChance, bool resentful)
    {
        var share = ctx.Config.Ties.HearsayShare;
        switch (tale.Kind)
        {
            case TaleKind.Theft:
                return TakeToHeart(ctx, listener, subject!, TieCause.HeardOfTheft, grudgeChance);
            case TaleKind.Death:
                return resentful
                    ? FeelingSystem.Resent(ctx, listener, tale.SubjectId, tale.SubjectName, share)
                    : FeelingSystem.Frighten(ctx, listener, tale.SubjectId, tale.SubjectName, share);
            case TaleKind.Pardon:
                listener.Traits.Obedience = Math.Max(0, listener.Traits.Obedience - (ctx.Config.Demands.Trial.PardonNearbyObedienceLoss * share));
                return true;
            default:
                listener.Traits.Faith = Math.Min(1, listener.Traits.Faith + ctx.Config.Demands.Confession.MercyHeardFaith);
                return true;
        }
    }

    /// <summary>The chance that this theft costs the thief an honest witness's goodwill, before the witness's own hunger.</summary>
    private static double TheftGrudgeChance(SimContext ctx, Villager thief)
    {
        var cfg = ctx.Config.Ties.Theft;
        return cfg.Chance * (DemandFacts.BreaksThisYear(ctx, thief) >= cfg.RepeatBreaks ? cfg.RepeatFactor : 1);
    }

    /// <summary>
    /// An honest grown-up may take a grudge against a grown-up thief – never against family. A friend gets no grudge: the
    /// friendship suffers instead. An old grudge is always refreshed by what its holder sees. True if anything changed.
    /// </summary>
    private static bool TakeToHeart(SimContext ctx, Villager v, Villager thief, TieCause cause, double chance)
    {
        var cfg = ctx.Config.Ties.Theft;
        if (!CanTakeToHeart(ctx, v, thief))
        {
            return false;
        }

        if (cause == TieCause.WitnessedTheft && GrudgeRules.Holds(v, thief.Id))
        {
            return GrudgeRules.Take(ctx, v, thief, cause);
        }

        // One roll against both chances, so whether anyone is hungry is only looked up when it decides.
        var roll = ctx.Random.NextDouble();
        if (roll >= chance && (roll >= chance * cfg.HungryFactor || !IsHungryOrHasHungryFriend(ctx, v)))
        {
            return false;
        }

        if (IsFriend(v, thief.Id))
        {
            TieSystem.Strain(ctx, v, thief, cfg.FriendStrain);
            return true;
        }

        return GrudgeRules.Take(ctx, v, thief, cause);
    }

    private static bool CanTakeToHeart(SimContext ctx, Villager v, Villager thief) =>
        v.Traits.Greed <= ctx.Config.Ties.Theft.HonestMaxGreed && v != thief && v.Stage != LifeStage.Child && thief.Stage != LifeStage.Child
        && !FamilyRules.AreKin(v, thief);

    private static bool IsHungryOrHasHungryFriend(SimContext ctx, Villager v)
    {
        var hungry = ctx.Config.Chaos.HungryLevel;
        if (v.Needs.Hunger >= hungry)
        {
            return true;
        }

        foreach (var t in v.Ties)
        {
            if (t.Kind == TieKind.Friend && ctx.FindVillager(t.OtherId) is { } friend && friend.Needs.Hunger >= hungry)
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsFriend(Villager v, int otherId)
    {
        foreach (var t in v.Ties)
        {
            if (t.OtherId == otherId && t.Kind == TieKind.Friend)
            {
                return true;
            }
        }

        return false;
    }
}
