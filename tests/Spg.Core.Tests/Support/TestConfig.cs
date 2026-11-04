using Spg.Core.Config;

namespace Spg.Core.Tests.Support;

/// <summary>Shared default config for tests (loaded once).</summary>
public static class TestConfig
{
    private static readonly Lazy<GameConfig> Lazy = new(ConfigLoader.LoadDefault);

    public static GameConfig Default => Lazy.Value;
}
