using Spg.Core.Config;
using Spg.Core.Model;
using Spg.Core.Time;

namespace Spg.Core.Laws;

/// <summary>
/// "Has just broken a law": within <c>divinePower.recentBreakWindowHours</c> of now. Only prayers use it, to tell who asks
/// to lift a law they keep from who has just broken it. A smite's guilt counts a year (<see cref="Demands.DemandFacts.IsGuilty"/>).
/// </summary>
public static class RecentBreak
{
    public static bool Of(Villager villager, GameClock clock, DivinePowerConfig config, long tick) =>
        villager.LastLawBrokenTick is { } at && clock.HoursAt(tick - at) <= config.RecentBreakWindowHours;
}
