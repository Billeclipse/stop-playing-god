using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Spg.Playtest;

/// <summary>
/// File naming and hashing for playtest logs, kept out of the host so every host names files the same way:
/// <c>run-YYYYMMDD-HHMMSS-seed&lt;seed&gt;.json</c> and the matching <c>.md</c>.
/// </summary>
public static class PlaytestFiles
{
    /// <summary>The base name (no extension) of a run's files, from the run's local start time and seed.</summary>
    public static string BaseName(DateTime startedLocal, long seed) =>
        string.Create(CultureInfo.InvariantCulture, $"run-{startedLocal:yyyyMMdd-HHmmss}-seed{seed}");

    /// <summary>The first 12 hex digits of the SHA-256 of <paramref name="text"/> (UTF-8) – enough to tell configs apart.</summary>
    public static string ShortHash(string text) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..12].ToLowerInvariant();

    /// <summary>
    /// The build a header names: the core version plus the first 7 digits of the commit found after the "+" of an
    /// assembly's informational version ("1.0.0+1bdb65c0…" → "0.1.0+1bdb65c"); just the version without one.
    /// </summary>
    public static string BuildName(string coreVersion, string? informationalVersion)
    {
        var plus = informationalVersion?.IndexOf('+', StringComparison.Ordinal) ?? -1;
        var commit = plus >= 0 ? informationalVersion![(plus + 1)..] : string.Empty;
        return commit.Length == 0 ? coreVersion : $"{coreVersion}+{commit[..Math.Min(7, commit.Length)]}";
    }

    /// <summary>"yyyy-MM-ddTHH:mm:ss" – how a header stores the local start time.</summary>
    public static string LocalStamp(DateTime local) => local.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture);
}
