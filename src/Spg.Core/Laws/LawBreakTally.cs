using Spg.Core.Events;
using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>
/// How many people broke each law within the last year – the plain fact behind the side panel's "62 of 74 kept it this year". Counts
/// what the event bus reports and is no part of <see cref="TownState"/>: it changes no rule and no save.
/// </summary>
public sealed class LawBreakTally
{
    private readonly SimContext _ctx;
    private readonly Dictionary<LawId, Dictionary<int, long>> _lastBreak = new();

    /// <summary>Starts counting now.</summary>
    public LawBreakTally(SimContext ctx)
    {
        _ctx = ctx;
        ctx.Events.Subscribe<LawBroken>(e =>
        {
            if (!_lastBreak.TryGetValue(e.Law, out var people))
            {
                _lastBreak[e.Law] = people = new Dictionary<int, long>();
            }

            people[e.VillagerId] = e.Tick;
        });
    }

    /// <summary>Living villagers who broke <paramref name="law"/> in the last year.</summary>
    public int ThisYear(LawId law)
    {
        if (!_lastBreak.TryGetValue(law, out var people))
        {
            return 0;
        }

        var since = _ctx.Tick - _ctx.Clock.TicksPerYear;
        var count = 0;
        foreach (var v in _ctx.State.Villagers)
        {
            count += people.TryGetValue(v.Id, out var at) && at > since ? 1 : 0;
        }

        return count;
    }
}
