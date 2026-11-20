using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Spg.Playtest;

/// <summary>
/// One playtest run as a file: a version, a header, and the ordered records. Exists so a run can be written by the
/// game, read back by SimRunner and summarised by <see cref="PlaytestAnalyzer"/> anywhere. A log from a newer build
/// (an unknown <see cref="Version"/>) is refused with a clear message rather than half read.
/// </summary>
public sealed class PlaytestLog
{
    /// <summary>The only log version this build reads and writes.</summary>
    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, // a local file: "+" and "–" stay readable
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public int Version { get; init; } = CurrentVersion;

    public required PlaytestHeader Header { get; init; }

    public List<PlaytestRecord> Records { get; init; } = new();

    /// <summary>The log as indented JSON (culture-invariant).</summary>
    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>Reads a log; throws <see cref="NotSupportedException"/> for a version other than <see cref="CurrentVersion"/>.</summary>
    public static PlaytestLog FromJson(string json)
    {
        using (var document = JsonDocument.Parse(json))
        {
            var version = document.RootElement.TryGetProperty("version", out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt32() : 0;
            if (version != CurrentVersion)
            {
                throw new NotSupportedException(
                    $"This playtest log is version {version}; this build reads version {CurrentVersion} only. Use the build that wrote it (or a newer SimRunner).");
            }
        }

        return JsonSerializer.Deserialize<PlaytestLog>(json, Options) ?? throw new InvalidDataException("The playtest log is empty.");
    }
}
