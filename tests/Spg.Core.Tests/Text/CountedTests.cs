using Spg.Core.Judgment;
using Spg.Core.Text;

namespace Spg.Core.Tests.Text;

public sealed class CountedTests
{
    [Theory]
    [InlineData(1, "1 villager")]
    [InlineData(0, "0 villagers")]
    [InlineData(2, "2 villagers")]
    [InlineData(11, "11 villagers")]
    [InlineData(0.96, "1 villager")] // agrees with what is printed, not the raw value
    public void Of_PicksTheWordThatAgreesWithThePrintedNumber(double count, string expected) =>
        Assert.Equal(expected, Counted.Of(count, "villager", "villagers"));

    [Theory]
    [InlineData(1, "0.#", "1 day")]
    [InlineData(1.5, "0.#", "1.5 days")]
    [InlineData(1, "0.0", "1.0 years")] // "1.0" is not "1": English keeps the plural
    public void Of_UsesTheFormat(double count, string format, string expected)
    {
        var (one, many) = expected.EndsWith("years", StringComparison.Ordinal) ? ("year", "years") : ("day", "days");
        Assert.Equal(expected, Counted.Of(count, one, many, format));
    }

    [Fact]
    public void QaCases_ReadInTheSingular()
    {
        Assert.Equal("You inspired 1 villager.", $"You inspired {Counted.Of(1, "villager", "villagers")}.");
        Assert.Equal("1 divine act", Counted.Of(1, "divine act", "divine acts"));
        Assert.Equal("1 law broken", Counted.Of(1, "law", "laws") + " broken");
    }

    [Fact]
    public void ReasonTemplates_FollowTheSameRule()
    {
        foreach (var n in new[] { 0, 1, 2 })
        {
            Assert.Equal(Counted.Of(n, "time", "times"), ReasonText.Format("{count} {count|time|times}", ("count", n)));
        }
    }
}
