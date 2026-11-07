using Spg.Core.Config;
using Spg.Core.Model;
using Spg.Core.Time;

namespace Spg.Core.Laws;

/// <summary>
/// "Broke a law recently": within <c>divinePower.recentBreakWindowHours</c> of now. One definition shared by Smite
/// (the Verdict judges whether the smitten had done anything wrong lately) and the villager board, so the board's
/// marker means exactly what the Verdict will count.
/// </summary>
public static class RecentBreak
{
    public static bool Of(Villager villager, GameClock clock, DivinePowerConfig config, long tick) =>
        villager.LastLawBrokenTick is { } at && clock.HoursAt(tick - at) <= config.RecentBreakWindowHours;
}
