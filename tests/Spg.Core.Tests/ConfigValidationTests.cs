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
    public void ABirthBrakeBelowAFullHouse_IsReported()
    {
        var c = TestConfig.Default with { Reproduction = TestConfig.Default.Reproduction with { MaxHomeCrowding = 0.9 } };
        Assert.Contains(c.Validate(), e => e.Contains("reproduction.maxHomeCrowding", StringComparison.Ordinal));
    }

    [Fact]
    public void Loader_RejectsAnInvalidFile()
    {
        var json = ConfigLoader.ReadResource(ConfigLoader.BalanceResource).Replace("\"maxBreakChance\": 0.9", "\"maxBreakChance\": 9");
        var ex = Assert.Throws<InvalidDataException>(() => ConfigLoader.Load(json, ConfigLoader.ReadResource(ConfigLoader.NamesResource), ConfigLoader.ReadResource(ConfigLoader.VerdictResource)));
        Assert.Contains("laws.maxBreakChance", ex.Message);
    }
}
