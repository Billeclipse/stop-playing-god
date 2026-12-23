using Spg.Core.Config;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests;

public sealed class ConfigValidationTests
{
    [Fact]
    public void DefaultConfig_IsValid()
    {
        Assert.Empty(TestConfig.Default.Validate());
    }

    [Fact]
    public void ChanceAboveOne_IsReported_WithItsJsonName()
    {
        var c = TestConfig.Default with { Work = TestConfig.Default.Work with { BuilderShare = 1.5 } };
        Assert.Contains(c.Validate(), e => e.StartsWith("work.builderShare = 1.5", StringComparison.Ordinal));
    }

    [Fact]
    public void NestedEventSettings_AreNamedFully()
    {
        var chaos = TestConfig.Default.Chaos;
        var c = TestConfig.Default with { Chaos = chaos with { Riot = chaos.Riot with { DailyChance = -0.1 } } };
        Assert.Contains(c.Validate(), e => e.StartsWith("chaos.riot.dailyChance", StringComparison.Ordinal));
    }

    [Fact]
    public void ThresholdsOutOfOrder_AreReported()
    {
        var c = TestConfig.Default with { Chaos = TestConfig.Default.Chaos with { Thresholds = [25, 75, 50, 100] } };
        Assert.Contains(c.Validate(), e => e.Contains("strictly ascending", StringComparison.Ordinal));
    }

    [Fact]
    public void InconsistentAges_AreReported()
    {
        var c = TestConfig.Default with { Aging = TestConfig.Default.Aging with { ElderAgeYears = 10 } };
        Assert.Contains(c.Validate(), e => e.Contains("aging.elderAgeYears", StringComparison.Ordinal));
    }

    [Fact]
    public void ChildrenMovingOutAlone_IsReported()
    {
        var c = TestConfig.Default with { Housing = TestConfig.Default.Housing with { MoveOutAloneAgeYears = TestConfig.Default.Aging.AdultAgeYears - 1 } };
        Assert.Contains(c.Validate(), e => e.Contains("housing.moveOutAloneAgeYears", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(30)]
    public void BirthCooldownOutsideTheFertileYears_IsReported(double years)
    {
        var c = TestConfig.Default with { Reproduction = TestConfig.Default.Reproduction with { CooldownYears = years } };
        Assert.Contains(c.Validate(), e => e.Contains("reproduction.cooldownYears", StringComparison.Ordinal));
    }

    [Fact]
    public void BadTies_AreReported()
    {
        var ties = TestConfig.Default.Ties;
        void Reports(TiesConfig t, string setting) =>
            Assert.Contains((TestConfig.Default with { Ties = t }).Validate(), e => e.Contains(setting, StringComparison.Ordinal));

        Reports(ties with { SampleHours = [] }, "ties.sampleHours");
        Reports(ties with { SampleHours = [8, 24] }, "ties.sampleHours");
        Reports(ties with { SampleHours = [8, 8] }, "ties.sampleHours");
        Reports(ties with { FadeYears = 0 }, "ties.fadeYears");
        Reports(ties with { GrudgeFadeYears = 0 }, "ties.grudgeFadeYears");
        Reports(ties with { FeudMinGrudges = 1 }, "ties.feudMinGrudges");
        Reports(ties with { Theft = ties.Theft with { RepeatFactor = 0.5 } }, "ties.theft");
        Reports(ties with { Quarrel = ties.Quarrel with { ChancePerMeeting = 2 } }, "ties.quarrel.chancePerMeeting");
        Reports(ties with { FriendYears = 0.5 }, "ties.friendYears");
        Reports(ties with { AdultMaxFriends = 1 }, "ties: adults");
        Reports(ties with { ChatterHappiness = -1 }, "ties.chatterHappiness");
        Reports(ties with { Mourning = ties.Mourning with { TempleVisitHours = 0 } }, "ties.mourning.templeVisitHours");
        Reports(ties with { Mourning = ties.Mourning with { Close = ties.Mourning.Light, Light = ties.Mourning.Close } }, "ties.mourning.close");
    }

    [Fact]
    public void Loader_RejectsAnInvalidFile()
    {
        var json = ConfigLoader.ReadResource(ConfigLoader.BalanceResource).Replace("\"maxBreakChance\": 0.9", "\"maxBreakChance\": 9");
        var ex = Assert.Throws<InvalidDataException>(() => ConfigLoader.Load(json, ConfigLoader.ReadResource(ConfigLoader.NamesResource), ConfigLoader.ReadResource(ConfigLoader.VerdictResource)));
        Assert.Contains("laws.maxBreakChance", ex.Message);
    }
}
