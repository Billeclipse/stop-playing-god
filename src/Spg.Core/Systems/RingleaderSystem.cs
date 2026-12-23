using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;
using Spg.Core.World;

namespace Spg.Core.Systems;

/// <summary>
/// Ringleaders (docs/design-v0.3.md §B5 #9). While there is a law to defy, each of them stirs at most one friend a day; and
/// when enough of such a clique stand together out of doors in a restless town, they may start a riot that everyone
/// suffers. Defiance moves along friendships – the town-wide wave is only ChaosEventSystem's backstop.
/// </summary>
public sealed class RingleaderSystem : ISimulationSystem
{
    // Scratch, refilled on use.
    private readonly List<Villager> _friends = new();

    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        if (ctx.State.ActiveLaws.Count == 0 || ctx.State.IsLost)
        {
            return;
        }

        if (ctx.Clock.IsStartOfDay(ctx.Tick))
        {
            Stir(ctx);
        }

        if (ctx.State.Chaos >= ctx.Config.Ties.Ringleader.RiotMinChaos && TieSystem.IsSampleHour(ctx))
        {
            Gather(ctx);
        }
    }

    private void Stir(SimContext ctx)
    {
        var cfg = ctx.Config.Ties.Ringleader;
        var until = ctx.Hour + ctx.Clock.YearsToHours(cfg.DefiantYears);
        foreach (var leader in ctx.State.Villagers)
        {
            if (!Roles.IsRingleader(ctx, leader))
            {
                continue;
            }

            _friends.Clear();
            foreach (var friend in Roles.Friends(ctx, leader))
            {
                if (friend.Stage != LifeStage.Child && !Roles.IsStirred(ctx, friend))
                {
                    _friends.Add(friend);
                }
            }

            if (_friends.Count > 0 && ctx.Random.Chance(cfg.StirChance))
            {
                var friend = ctx.Random.Pick(_friends);
                friend.DefiantUntilHour = until;
                ctx.Publish(new DefianceStirred(ctx.Tick, leader.Id, friend.Id));
            }
        }
    }

    /// <summary>At most one riot each time: it empties the street, and those who began it have had their say.</summary>
    private void Gather(SimContext ctx)
    {
        var cfg = ctx.Config.Ties.Ringleader;
        foreach (var leader in ctx.State.Villagers)
        {
            var place = TieSystem.PlaceOf(ctx, leader);
            if (place is not < 0 || !Roles.IsRingleader(ctx, leader)) // below 0: the fields, the plaza, the temple
            {
                continue;
            }

            _friends.Clear();
            foreach (var friend in Roles.Friends(ctx, leader))
            {
                if (TieSystem.PlaceOf(ctx, friend) == place)
                {
                    _friends.Add(friend);
                }
            }

            if (_friends.Count + 1 < cfg.RiotMinClique || !_friends.Exists(f => Roles.IsStirred(ctx, f)) || !ctx.Random.Chance(cfg.RiotChance))
            {
                continue;
            }

            foreach (var friend in _friends)
            {
                friend.DefiantUntilHour = 0;
            }

            _friends.Insert(0, leader);
            ChaosEventSystem.Riot(ctx, ctx.Config.Chaos.Riot, 1, leader, _friends.ConvertAll(v => v.Id));
            return;
        }
    }
}
