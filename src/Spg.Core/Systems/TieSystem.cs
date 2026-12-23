using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.World;

namespace Spg.Core.Systems;

/// <summary>
/// Friendships. At a few hours a day everyone spends time with a few of the people around them: strangers become
/// acquaintances, acquaintances grow closer, and friends who meet chat. At the start of each day friendships form and
/// everything wears off a little, so a bond needs regular company. Family is never a tie. Runs after the activity
/// system, when everyone is where this hour's work or rest takes them.
/// </summary>
public sealed class TieSystem : ISimulationSystem
{
    private const int LeftField = -1;
    private const int RightField = -2;
    private const int Plaza = -3;
    private const int Temple = -4;
    private const int Nowhere = int.MinValue;
    private const double Full = 1 - 1e-9;

    // Scratch, refilled at every sample: nothing here outlives a tick, so it is not part of the saved state. The arrays
    // are indexed by villager id: this runs thousands of times a game day, and a dictionary costs a quarter more (D109).
    private readonly Dictionary<int, List<Villager>> _byPlace = new();
    private int[] _placeOf = [];
    private int[] _picks = [];
    private readonly List<int> _known = new();

    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        if (ctx.Clock.IsStartOfDay(ctx.Tick))
        {
            FormFriendships(ctx);
            Fade(ctx);
        }

        if (IsSampleHour(ctx))
        {
            Sample(ctx);
        }
    }

    /// <summary>True at the hours of the day at which the town looks who is together with whom.</summary>
    public static bool IsSampleHour(SimContext ctx)
    {
        foreach (var hour in ctx.Config.Ties.SampleHours)
        {
            if (ctx.Clock.CoversHour(ctx.Tick, hour))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A friendship loses strength on both sides – and ends if nothing is left.</summary>
    public static void Strain(SimContext ctx, Villager a, Villager b, double loss)
    {
        var i = FriendIndex(a, b.Id);
        var j = FriendIndex(b, a.Id);
        if (a.Ties[i].Strength - loss <= 1e-9)
        {
            EndFriendship(ctx, a, b.Id);
            return;
        }

        a.Ties[i] = a.Ties[i] with { Strength = a.Ties[i].Strength - loss };
        b.Ties[j] = b.Ties[j] with { Strength = b.Ties[j].Strength - loss };
    }

    /// <summary>The most friends this villager can have at their age.</summary>
    public static int MaxFriends(TiesConfig cfg, Villager v) => v.Stage == LifeStage.Child ? cfg.ChildMaxFriends : cfg.AdultMaxFriends;

    /// <summary>Forgets everyone who just died (after <see cref="MourningSystem.OnDeaths"/>, which needs the ties).</summary>
    public static void RemoveDead(SimContext ctx, IReadOnlyList<Villager> dead)
    {
        foreach (var v in ctx.State.Villagers)
        {
            foreach (var d in dead)
            {
                v.Acquaintances.RemoveAll(a => a.OtherId == d.Id);
                for (var i = v.Ties.Count - 1; i >= 0; i--)
                {
                    if (v.Ties[i].OtherId == d.Id)
                    {
                        ctx.Publish(new TieEnded(ctx.Tick, v.Id, d.Id, v.Ties[i].Kind));
                        v.Ties.RemoveAt(i);
                    }
                }
            }
        }
    }

    private void Sample(SimContext ctx)
    {
        foreach (var group in _byPlace.Values)
        {
            group.Clear();
        }

        var companions = ctx.Config.Ties.CompanionsPerSample;
        ClearScratch(ctx.State.Villagers, companions);
        foreach (var v in ctx.State.Villagers)
        {
            if (PlaceOf(ctx, v) is not { } place)
            {
                continue;
            }

            if (!_byPlace.TryGetValue(place, out var group))
            {
                _byPlace[place] = group = new List<Villager>();
            }

            group.Add(v);
            _placeOf[v.Id] = place;
        }

        foreach (var v in ctx.State.Villagers)
        {
            var place = _placeOf[v.Id];
            if (place == Nowhere || _byPlace[place] is not { Count: >= 2 } here)
            {
                continue;
            }

            for (var i = 0; i < companions; i++)
            {
                // The first hour goes to someone they know, if one is here; the rest to whoever is around.
                var other = (i == 0 ? KnownHere(ctx, v, place) : null) ?? ctx.Random.Pick(here);
                if (other != v && !FamilyRules.AreKin(v, other) && !Picked(v.Id, other.Id, companions) && !Picked(other.Id, v.Id, companions))
                {
                    _picks[(v.Id * companions) + i] = other.Id;
                    Meet(ctx, v, other, place);
                }
            }
        }
    }

    private void ClearScratch(List<Villager> villagers, int companions)
    {
        var ids = villagers.Count == 0 ? 0 : villagers[^1].Id + 1; // villagers are in id order
        if (_placeOf.Length < ids || _picks.Length < ids * companions)
        {
            _placeOf = new int[ids * 2];
            _picks = new int[ids * 2 * companions];
        }

        Array.Fill(_placeOf, Nowhere);
        Array.Clear(_picks);
    }

    /// <summary>Did <paramref name="id"/> already spend time with <paramref name="otherId"/> in this sample (as the one who picked)?</summary>
    private bool Picked(int id, int otherId, int companions)
    {
        for (var i = 0; i < companions; i++)
        {
            if (_picks[(id * companions) + i] == otherId)
            {
                return true;
            }
        }

        return false;
    }

    private Villager? KnownHere(SimContext ctx, Villager v, int place)
    {
        _known.Clear();
        foreach (var t in v.Ties)
        {
            AddIfHere(t.Kind == TieKind.Friend ? t.OtherId : 0);
        }

        foreach (var a in v.Acquaintances)
        {
            AddIfHere(a.OtherId);
        }

        return _known.Count == 0 ? null : ctx.FindVillager(ctx.Random.Pick(_known));

        void AddIfHere(int id)
        {
            if (id < _placeOf.Length && _placeOf[id] == place)
            {
                _known.Add(id);
            }
        }
    }

    private static void Meet(SimContext ctx, Villager a, Villager b, int place)
    {
        var cfg = ctx.Config.Ties;
        var gain = GainPerMeeting(ctx.Config, AreAlike(cfg, a, b));
        if (FriendIndex(a, b.Id) is var i and >= 0)
        {
            var j = FriendIndex(b, a.Id);
            a.Ties[i] = a.Ties[i] with { Strength = Math.Min(1, a.Ties[i].Strength + gain) };
            b.Ties[j] = b.Ties[j] with { Strength = Math.Min(1, b.Ties[j].Strength + gain) };
            if (place < 0)
            {
                a.Needs.Happiness = Math.Min(100, a.Needs.Happiness + cfg.ChatterHappiness);
                b.Needs.Happiness = Math.Min(100, b.Needs.Happiness + cfg.ChatterHappiness);
                ctx.Publish(new FriendsChatted(ctx.Tick, a.Id, b.Id));
            }

            return;
        }

        var cause = place switch
        {
            LeftField or RightField => TieCause.Fields,
            Plaza => TieCause.Plaza,
            Temple => TieCause.Temple,
            _ => TieCause.Home,
        };
        GetCloser(cfg, a, b.Id, gain, cause);
        GetCloser(cfg, b, a.Id, gain, cause);
    }

    /// <summary>Raises the affinity; a stranger takes a free place in the list, or that of someone barely known.</summary>
    private static void GetCloser(TiesConfig cfg, Villager v, int otherId, double gain, TieCause cause)
    {
        var list = v.Acquaintances;
        var weakest = -1;
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i].OtherId == otherId)
            {
                list[i] = new Acquaintance(otherId, Math.Min(1, list[i].Affinity + gain), cause);
                return;
            }

            if (weakest < 0 || list[i].Affinity < list[weakest].Affinity)
            {
                weakest = i;
            }
        }

        var stranger = new Acquaintance(otherId, gain, cause);
        if (list.Count < cfg.MaxAcquaintances)
        {
            list.Add(stranger);
        }
        else if (list[weakest].Affinity < gain)
        {
            list[weakest] = stranger;
        }
    }

    private static void FormFriendships(SimContext ctx)
    {
        foreach (var v in ctx.State.Villagers)
        {
            for (var i = 0; i < v.Acquaintances.Count; i++)
            {
                var a = v.Acquaintances[i];
                if (a.Affinity < Full || ctx.FindVillager(a.OtherId) is not { } other || FamilyRules.AreKin(v, other)
                    || GrudgeRules.Holds(v, other.Id) || GrudgeRules.Holds(other, v.Id)
                    || !HasRoom(ctx.Config.Ties, v, out var mine) || !HasRoom(ctx.Config.Ties, other, out var theirs))
                {
                    continue;
                }

                EndFriendship(ctx, v, mine);
                EndFriendship(ctx, other, theirs);
                v.Ties.Add(new Tie(other.Id, TieKind.Friend, 1, ctx.Tick, a.MetAt));
                other.Ties.Add(new Tie(v.Id, TieKind.Friend, 1, ctx.Tick, a.MetAt));
                v.Acquaintances.RemoveAt(i--);
                other.Acquaintances.RemoveAll(x => x.OtherId == v.Id);
                ctx.Publish(new TieFormed(ctx.Tick, v.Id, other.Id, TieKind.Friend));
            }
        }
    }

    /// <summary>
    /// Can this villager take one more friend? When they are at their cap the weakest friendship gives way – but only
    /// one that has begun to wear off, so friends who see each other every day are never swapped for a new face.
    /// </summary>
    private static bool HasRoom(TiesConfig cfg, Villager v, out int? givesWay)
    {
        givesWay = null;
        var friends = 0;
        var weakest = double.MaxValue;
        foreach (var t in v.Ties)
        {
            if (t.Kind == TieKind.Friend)
            {
                friends++;
                if (t.Strength < weakest)
                {
                    weakest = t.Strength;
                    givesWay = t.OtherId;
                }
            }
        }

        if (friends < MaxFriends(cfg, v))
        {
            givesWay = null;
            return true;
        }

        return weakest < Full;
    }

    /// <summary>A day passes: every tie and acquaintance wears off a little; what is worn out, or became family, ends.</summary>
    private static void Fade(SimContext ctx)
    {
        var loss = 1 / (ctx.Config.Ties.FadeYears * ctx.Config.Time.DaysPerYear);
        var grudgeLoss = 1 / (ctx.Config.Ties.GrudgeFadeYears * ctx.Config.Time.DaysPerYear);
        foreach (var v in ctx.State.Villagers)
        {
            for (var i = v.Acquaintances.Count - 1; i >= 0; i--)
            {
                var a = v.Acquaintances[i];
                if (a.Affinity - loss <= 1e-9)
                {
                    v.Acquaintances.RemoveAt(i);
                }
                else
                {
                    v.Acquaintances[i] = a with { Affinity = a.Affinity - loss };
                }
            }

            for (var i = v.Ties.Count - 1; i >= 0; i--)
            {
                var t = v.Ties[i];
                var tieLoss = t.Kind == TieKind.Friend ? loss : grudgeLoss;
                var nowFamily = v.PartnerId == t.OtherId; // blood family never had a tie
                if (t.Strength - tieLoss <= 1e-9 || nowFamily)
                {
                    v.Ties.RemoveAt(i);

                    // Both sides of a friendship end in this same pass; say it once.
                    if (t.Kind != TieKind.Friend || v.Id < t.OtherId)
                    {
                        ctx.Publish(new TieEnded(ctx.Tick, v.Id, t.OtherId, t.Kind));
                    }
                }
                else
                {
                    v.Ties[i] = t with { Strength = t.Strength - tieLoss };
                }
            }
        }
    }

    private static void EndFriendship(SimContext ctx, Villager v, int? otherId)
    {
        if (ctx.FindVillager(otherId) is { } other)
        {
            v.Ties.RemoveAt(FriendIndex(v, other.Id));
            other.Ties.RemoveAt(FriendIndex(other, v.Id));
            ctx.Publish(new TieEnded(ctx.Tick, v.Id, other.Id, TieKind.Friend));
        }
    }

    /// <summary>
    /// What one meeting adds: enough that company at every sampled hour outruns the daily fading and fills the bond in
    /// exactly the configured years.
    /// </summary>
    private static double GainPerMeeting(GameConfig config, bool alike)
    {
        var cfg = config.Ties;
        var years = alike ? cfg.AlikeFriendYears : cfg.FriendYears;
        return ((1 / years) + (1 / cfg.FadeYears)) / (config.Time.DaysPerYear * cfg.SampleHours.Count);
    }

    private static bool AreAlike(TiesConfig cfg, Villager a, Villager b) =>
        (Math.Abs(a.Traits.Obedience - b.Traits.Obedience) + Math.Abs(a.Traits.Faith - b.Traits.Faith) + Math.Abs(a.Traits.Greed - b.Traits.Greed)) / 3
        <= cfg.AlikeMaxDifference;

    private static int FriendIndex(Villager v, int otherId)
    {
        for (var i = 0; i < v.Ties.Count; i++)
        {
            if (v.Ties[i].OtherId == otherId && v.Ties[i].Kind == TieKind.Friend)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Where a villager can keep company this hour: a field band, the plaza, the temple or their house (its id).</summary>
    internal static int? PlaceOf(SimContext ctx, Villager v) => v.Activity switch
    {
        Activity.GatherFood => v.Tile.X < ctx.Layout.Width / 2 ? LeftField : RightField,
        Activity.Socialise => Plaza,
        Activity.Worship => Temple,
        Activity.Sleep or Activity.Idle => v.HomeId,
        _ => null,
    };
}
