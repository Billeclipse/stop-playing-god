using Spg.Core.Model;

namespace Spg.Core.Systems;

/// <summary>
/// Friends grow alike (docs/design-v0.3.md §B5 #6): once a day obedience, faith and greed take a small step toward the average
/// of the friends'. Everyone looks at how their friends were before the day's step, so the order of villagers does not matter.
/// </summary>
public sealed class InfluenceSystem : ISimulationSystem
{
    // Scratch, refilled each day: nothing here outlives a tick.
    private readonly List<(double Obedience, double Faith, double Greed)> _steps = new();

    /// <inheritdoc />
    public void Update(SimContext ctx)
    {
        var cfg = ctx.Config.Ties.Influence;
        if (!ctx.Clock.IsStartOfDay(ctx.Tick) || cfg.GapShare <= 0)
        {
            return;
        }

        var step = 1 - Math.Pow(1 - cfg.GapShare, 1 / (cfg.Years * ctx.Config.Time.DaysPerYear));
        var villagers = ctx.State.Villagers;
        _steps.Clear();
        foreach (var v in villagers)
        {
            double obedience = 0, faith = 0, greed = 0;
            var friends = 0;
            foreach (var t in v.Ties)
            {
                if (t.Kind == TieKind.Friend && ctx.FindVillager(t.OtherId) is { Traits: var o })
                {
                    obedience += o.Obedience;
                    faith += o.Faith;
                    greed += o.Greed;
                    friends++;
                }
            }

            var mine = v.Traits;
            _steps.Add(friends == 0 ? default
                : (((obedience / friends) - mine.Obedience) * step, ((faith / friends) - mine.Faith) * step, ((greed / friends) - mine.Greed) * step));
        }

        for (var i = 0; i < villagers.Count; i++)
        {
            var traits = villagers[i].Traits;
            traits.Obedience += _steps[i].Obedience;
            traits.Faith += _steps[i].Faith;
            traits.Greed += _steps[i].Greed;
        }
    }
}
