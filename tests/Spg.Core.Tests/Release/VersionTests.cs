using System.Reflection;
using System.Text.RegularExpressions;

namespace Spg.Core.Tests.Release;

/// <summary>
/// One version everywhere (QA B02/B10, D106): <see cref="CoreInfo.Version"/> (what the playtest log stamps), the
/// assemblies' version (Directory.Build.props) and the Godot project's <c>application/config/version</c> must agree,
/// so a release can't ship as "0.1.0" or "1.0.0" again.
/// </summary>
public sealed partial class VersionTests
{
    [Fact]
    public void TheAssemblies_CarryCoreInfoVersion()
    {
        var info = typeof(CoreInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion;
        Assert.Equal(CoreInfo.Version, info.Split('+')[0]);
        Assert.Equal(CoreInfo.Version, typeof(Spg.Playtest.PlaytestSwitch).Assembly.GetName().Version!.ToString(3));
    }

    [Fact]
    public void TheGodotProject_CarriesCoreInfoVersion()
    {
        var project = File.ReadAllText(Path.Combine(RepoRoot(), "godot", "project.godot"));
        var match = ConfigVersion().Match(project);
        Assert.True(match.Success, "project.godot has no application/config/version");
        Assert.Equal(CoreInfo.Version, match.Groups[1].Value);
    }

    [Fact]
    public void ThisReleaseIs021() => Assert.Equal("0.2.1", CoreInfo.Version);

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "StopPlayingGod.sln")))
        {
            dir = dir.Parent;
        }

        return dir?.FullName ?? throw new InvalidOperationException("StopPlayingGod.sln not found above the test folder");
    }

    [GeneratedRegex(@"(?m)^config/version=""([^""]+)""")]
    private static partial Regex ConfigVersion();
}
