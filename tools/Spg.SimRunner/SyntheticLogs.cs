using Spg.Core.Config;
using Spg.Playtest;

namespace Spg.SimRunner;

/// <summary>
/// The pressure report's <c>--playtest-log</c> folder: hands out one recorder per seed and speed, then writes each
/// recorded run as <c>pressure-seed&lt;N&gt;-&lt;Speed&gt;.json</c> plus its Markdown summary. Without a folder it hands out
/// nothing and the report runs exactly as before.
/// </summary>
public sealed class SyntheticLogs(GameConfig config, string? folder)
{
    private readonly List<PlaytestRecorder> _pending = new();
    private readonly Dictionary<string, string> _hashes = PlaytestHeaders.EmbeddedConfigHashes();

    /// <summary>How many logs have been written so far.</summary>
    public int Written { get; private set; }

    /// <summary>A recorder for one run, or null when no folder was asked for.</summary>
    public PlaytestRecorder? Recorder(long seed, double speed)
    {
        if (folder is null)
        {
            return null;
        }

        var ticksPerYear = new Spg.Core.Time.GameClock(config.Time).TicksPerYear;
        var recorder = new PlaytestRecorder(PlaytestHeaders.For(config, ticksPerYear, seed, speed, "synthetic", _hashes));
        _pending.Add(recorder);
        return recorder;
    }

    /// <summary>Writes every recorder handed out since the last call.</summary>
    public void Write()
    {
        if (folder is null)
        {
            return;
        }

        Directory.CreateDirectory(folder);
        foreach (var recorder in _pending)
        {
            var header = recorder.Log.Header;
            var name = Path.Combine(folder, $"pressure-seed{header.Seed}-{header.SpeedName(header.StartSpeed)}");
            File.WriteAllText(name + ".json", recorder.Log.ToJson());
            File.WriteAllText(name + ".md", PlaytestMarkdown.Render(PlaytestAnalyzer.AnalyzeRun(recorder.Log, Path.GetFileName(name) + ".json")));
            Written++;
        }

        _pending.Clear();
    }
}
