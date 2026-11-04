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
        if (time.HoursPerTick <= 0 || time.HoursPerDay <= 0 || time.DaysPerYear <= 0 || time.DaysPerWeek <= 0)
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

    public int DayOfWeek(long tick) => (int)(DayAt(tick) % _time.DaysPerWeek);

    public int DayOfYear(long tick) => (int)(DayAt(tick) % _time.DaysPerYear);

    /// <summary>
    /// Seasonal multiplier 1 + amplitude·sin(…) over the year, smooth by the hour (years are only a few days long):
    /// peaks a quarter into the year ("summer"), bottoms out at three quarters ("winter"). Shared by the
    /// harvest rule and the HUD so the player can see why food dips.
    /// </summary>
    public double Season(long tick, double amplitude) =>
        1 + (amplitude * Math.Sin(2 * Math.PI * (HoursAt(tick) % HoursPerYear) / HoursPerYear));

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
