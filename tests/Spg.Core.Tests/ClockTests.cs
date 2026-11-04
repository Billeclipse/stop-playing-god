using Spg.Core.Config;
using Spg.Core.Tests.Support;
using Spg.Core.Time;

namespace Spg.Core.Tests;

public sealed class ClockTests
{
    private readonly GameClock _clock = new(TestConfig.Default.Time);

    [Fact]
    public void ComputesCalendar()
    {
        var t = TestConfig.Default.Time;
        var tick = ((t.DaysPerYear + 1) * t.HoursPerDay) + 5;
        Assert.Equal(1, _clock.YearAt(tick));
        Assert.Equal(5, _clock.HourOfDay(tick));
        Assert.True(_clock.CoversHour(tick, 5));
        Assert.False(_clock.IsStartOfDay(tick));
        Assert.True(_clock.IsStartOfYear(t.DaysPerYear * t.HoursPerDay));
    }

    [Fact]
    public void MultiHourTicks_CoverEveryHourOnce()
    {
        var clock = new GameClock(TestConfig.Default.Time with { HoursPerTick = 3 });
        var covered = Enumerable.Range(0, 8).Count(tick => clock.CoversHour(tick, 21));
        Assert.Equal(1, covered);
    }

    [Fact]
    public void RejectsZeroHoursPerTick()
    {
        Assert.Throws<ArgumentException>(() => new GameClock(TestConfig.Default.Time with { HoursPerTick = 0 }));
    }
}
