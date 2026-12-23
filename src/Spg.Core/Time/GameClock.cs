using Spg.Core.Config;

namespace Spg.Core.Time;

/// <summary>
/// Converts tick numbers into calendar terms. All "once a day" / "at 20:00" rules ask the clock instead of
/// doing modulo arithmetic themselves, so changing <see cref="TimeConfig.HoursPerTick"/> stays safe.
/// </summary>
public sealed class GameClock
{
    private readonly TimeConfig _time;

    /// <summary>Creates a clock for the given calendar.</summary>
    public GameClock(TimeConfig time)
    {
        if (time.HoursPerTick <= 0 || time.HoursPerDay <= 0 || time.DaysPerYear <= 0 || time.SeasonsPerYear <= 0)
        {
            throw new ArgumentException("Time config values must be positive.", nameof(time));
        }

        _time = time;
    }

    public int HoursPerTick => _time.HoursPerTick;

    public int HoursPerDay => _time.HoursPerDay;

    public int HoursPerYear => _time.HoursPerDay * _time.DaysPerYear;

    public long HoursAt(long tick) => tick * _time.HoursPerTick;

    public int HourOfDay(long tick) => (int)(HoursAt(tick) % _time.HoursPerDay);

    public long DayAt(long tick) => HoursAt(tick) / _time.HoursPerDay;

    public int YearAt(long tick) => (int)(DayAt(tick) / _time.DaysPerYear);

    /// <summary>The year as the player reads it: the first one is year 1. Every year on screen comes from here, so none is one behind (QA B03).</summary>
    public int YearNumber(long tick) => YearAt(tick) + 1;

    public int SeasonsPerYear => _time.SeasonsPerYear;

    public double HoursPerSeason => HoursPerYear / (double)_time.SeasonsPerYear;

    /// <summary>How far through the year this tick is, 0 (start) to just below 1.</summary>
    public double YearFraction(long tick) => (HoursAt(tick) % HoursPerYear) / (double)HoursPerYear;

    /// <summary>0-based season (0 = spring when there are four).</summary>
    public int SeasonIndex(long tick) => Math.Min(_time.SeasonsPerYear - 1, (int)(YearFraction(tick) * _time.SeasonsPerYear));

    /// <summary>
    /// The Rest Day: the last day that starts within each season; if a season is shorter than a day, the last day
    /// of each year. Either way it comes at least once a year.
    /// </summary>
    public bool IsRestDay(long tick)
    {
        if (HoursPerSeason < _time.HoursPerDay)
        {
            return DayAt(tick) % _time.DaysPerYear == _time.DaysPerYear - 1;
        }

        var dayStart = (HoursAt(tick) % HoursPerYear) - HourOfDay(tick);
        var nextDayStart = dayStart + _time.HoursPerDay;
        return nextDayStart >= HoursPerYear || (int)(nextDayStart / HoursPerSeason) > (int)(dayStart / HoursPerSeason);
    }

    public int DayOfYear(long tick) => (int)(DayAt(tick) % _time.DaysPerYear);

    /// <summary>
    /// Seasonal multiplier 1 + amplitude·sin(…) over the year, smooth by the hour (years are only a few days long):
    /// peaks in mid-summer (3/8 of the year), bottoms out in mid-winter (7/8). Shared by the
    /// harvest rule and the HUD so the player can see why food dips.
    /// </summary>
    public double Season(long tick, double amplitude) =>
        1 + (amplitude * Math.Sin(2 * Math.PI * (YearFraction(tick) - 0.125)));

    /// <summary>True when the given hour of day falls within this tick.</summary>
    public bool CoversHour(long tick, int hourOfDay)
    {
        var start = HourOfDay(tick);
        return hourOfDay >= start && hourOfDay < start + _time.HoursPerTick;
    }

    /// <summary>True on the first tick of each day.</summary>
    public bool IsStartOfDay(long tick) => CoversHour(tick, 0);

    /// <summary>True on the first tick of each year.</summary>
    public bool IsStartOfYear(long tick) => IsStartOfDay(tick) && DayAt(tick) % _time.DaysPerYear == 0;

    public bool IsNight(long tick)
    {
        var hour = HourOfDay(tick);
        return hour >= _time.NightStartHour || hour < _time.NightEndHour;
    }

    public double HoursToYears(double hours) => hours / HoursPerYear;

    public long YearsToHours(double years) => (long)Math.Round(years * HoursPerYear);

    public long TicksPerYear => HoursPerYear / _time.HoursPerTick;

    public long TicksPerDay => _time.HoursPerDay / _time.HoursPerTick;
}
