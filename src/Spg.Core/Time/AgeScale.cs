using Spg.Core.Config;

namespace Spg.Core.Time;

/// <summary>
/// The age in years of someone who has lived so many hours, and back. Children grow up faster than the calendar, so that
/// people come of age at 18 without slowing the town down (D133): only <see cref="SimContext.YearsOld"/> reads an age,
/// and only newcomers are created from one.
/// </summary>
public sealed class AgeScale
{
    private readonly AgingConfig _aging;
    private readonly GameClock _clock;

    /// <summary>Creates the scale for a run's ages and calendar.</summary>
    public AgeScale(AgingConfig aging, GameClock clock)
    {
        _aging = aging;
        _clock = clock;
    }

    /// <summary>The age in years after living <paramref name="ageHours"/>.</summary>
    public double YearsOld(long ageHours)
    {
        var lived = _clock.HoursToYears(ageHours);
        var childhood = _aging.ChildhoodCalendarYears;
        return lived >= childhood ? lived + (_aging.AdultAgeYears - childhood) : lived * _aging.AdultAgeYears / childhood;
    }

    /// <summary>The hours lived by someone of <paramref name="ageYears"/>.</summary>
    public long HoursLived(double ageYears)
    {
        var childhood = _aging.ChildhoodCalendarYears;
        return _clock.YearsToHours(ageYears >= _aging.AdultAgeYears
            ? ageYears - (_aging.AdultAgeYears - childhood)
            : ageYears * childhood / _aging.AdultAgeYears);
    }
}
