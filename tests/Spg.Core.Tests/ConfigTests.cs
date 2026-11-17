using System.Text.Json;
using Spg.Core.Config;

namespace Spg.Core.Tests;

public sealed class ConfigTests
{
    [Fact]
    public void Default_Loads_WithNames()
    {
        var config = ConfigLoader.LoadDefault();
        Assert.Equal(1, config.Time.HoursPerTick);
        Assert.True(config.Names.Female.Count > 10);
        Assert.True(config.Names.Male.Count > 10);
    }

    [Fact]
    public void UnknownKey_IsRejected()
    {
        var json = ConfigLoader.ReadResource(ConfigLoader.BalanceResource).Replace("\"time\": {", "\"time\": { \"typo\": 1,");
        Assert.ThrowsAny<JsonException>(() => ConfigLoader.Load(json));
    }

    [Fact]
    public void MissingKey_IsRejected()
    {
        var json = ConfigLoader.ReadResource(ConfigLoader.BalanceResource).Replace("\"hoursPerTick\": 1,", string.Empty);
        Assert.ThrowsAny<JsonException>(() => ConfigLoader.Load(json));
    }
}
