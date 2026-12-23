using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>
/// Charity (docs/design-v0.3.md §B5 #7): once a day someone devout, generous and not hungry themselves brings a meal from the
/// stores to a hungry friend, else to a hungry housemate. Runs after the decisions, so it reaches people on their way to
/// steal – and before the laws, which then have nothing to say. Whoever is about to eat anyway needs no help.
/// </summary>
public sealed class CharitySystem : ISimulationSystem
{
    // Scratch, refilled every tick.
    private readonly List<Villager> _hungry = new();

    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var cfg = ctx.Config.Ties.Charity;
        _hungry.Clear();
        foreach (var v in ctx.State.Villagers)
        {
            if (v.Needs.Hunger >= cfg.MinHunger && v.Activity is not (Activity.Eat or Activity.Sleep))
            {
                _hungry.Add(v);
            }
        }

        if (_hungry.Count == 0)
        {
            return;
        }

        var today = ctx.Clock.DayAt(ctx.Tick);
        foreach (var giver in ctx.State.Villagers)
        {
            if (giver.Traits.Faith >= cfg.MinFaith && giver.Traits.Greed <= cfg.MaxGreed && giver.Needs.Hunger < cfg.MaxOwnHunger
                && giver.Stage != LifeStage.Child && giver.Activity != Activity.Sleep && giver.LastMealGivenDay != today
                && (Find(giver, friend: true) ?? Find(giver, friend: false)) is { } receiver
                && ActivitySystem.TakeMeal(ctx, receiver, 1))
            {
                giver.LastMealGivenDay = today;
                _hungry.Remove(receiver);
                var stealing = receiver.Activity == Activity.StealFood;
                if (stealing)
                {
                    receiver.Activity = Activity.Idle;
                }

                ctx.Publish(new MealGiven(ctx.Tick, giver.Id, receiver.Id, stealing));
            }
        }
    }

    private Villager? Find(Villager giver, bool friend)
    {
        foreach (var v in _hungry)
        {
            if (v != giver && (friend ? giver.Ties.Exists(t => t.OtherId == v.Id && t.Kind == TieKind.Friend) : giver.HomeId is not null && v.HomeId == giver.HomeId))
            {
                return v;
            }
        }

        return null;
    }
}
