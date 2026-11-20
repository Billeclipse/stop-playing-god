using System.Text;
using Spg.Core.Config;
using Spg.Playtest;

namespace Spg.SimRunner;

/// <summary>
/// <c>--report playtest --file log.json</c> / <c>--dir folder</c>: the Markdown summary of playtest logs the game wrote
/// (docs/playtest-1a.md), with the one number only SimRunner can add – what the pressure model predicts for a player as
/// fast as this one, on the same seed and speed. <c>--dir</c> adds the runs side by side.
/// </summary>
public static class PlaytestReport
{
    public static int Run(GameConfig config, RunnerOptions options)
    {
        List<string> files;
        if (options.PlaytestFile is { } file)
        {
            files = [file];
        }
        else if (options.PlaytestDir is { } dir && Directory.Exists(dir))
        {
            files = Directory.GetFiles(dir, "*.json").OrderBy(f => f, StringComparer.Ordinal).ToList();
        }
        else
        {
            Console.Error.WriteLine(options.PlaytestDir is null ? "--report playtest needs --file <log.json> or --dir <folder>." : $"No folder {options.PlaytestDir}.");
            return 2;
        }

        var logs = new List<(string, PlaytestLog)>();
        foreach (var path in files)
        {
            try
            {
                logs.Add((Path.GetFileName(path), PlaytestLog.FromJson(File.ReadAllText(path))));
            }
            catch (Exception ex) when (ex is IOException or NotSupportedException or InvalidDataException or System.Text.Json.JsonException)
            {
                Console.Error.WriteLine($"{path}: {ex.Message}");
                return 2;
            }
        }

        if (logs.Count == 0)
        {
            Console.Error.WriteLine($"No playtest logs (*.json) in {options.PlaytestDir}.");
            return 2;
        }

        var current = PlaytestHeaders.EmbeddedConfigHashes(options.ConfigPath is null ? null : File.ReadAllText(options.ConfigPath));
        var summary = PlaytestAnalyzer.Analyze(logs);
        var runs = summary.Runs.Select(r => WithPrediction(config, r)).ToList();

        Console.OutputEncoding = Encoding.UTF8;
        foreach (var run in runs.Where(r => !SameTuning(r.Header.ConfigHashes, current)))
        {
            Console.WriteLine($"> Note: {run.Source} was played on different tuning than this SimRunner's config; the model below uses the current config.");
            Console.WriteLine();
        }

        Console.Write(PlaytestMarkdown.Render(new PlaytestSummary(runs), acrossRuns: options.PlaytestDir is not null));
        return 0;
    }

    /// <summary>Runs the latency model for the run's seed at its main speed with its median seconds per card.</summary>
    public static PlaytestRunSummary WithPrediction(GameConfig config, PlaytestRunSummary run)
    {
        if (run.Prediction is not { } p || p.LatencySeconds <= 0)
        {
            return run;
        }

        var model = PressureReport.Play(config, run.Header.Seed, p.LatencySeconds, p.Speed);
        var raised = model.Raised.Values.Sum();
        var missed = raised == 0 ? 0 : model.Missed.Values.Sum() / (double)raised;
        return run with { Prediction = p with { PredictedMissShare = missed } };
    }

    private static bool SameTuning(Dictionary<string, string> logged, Dictionary<string, string> current) =>
        current.All(kv => logged.TryGetValue(kv.Key, out var hash) && hash == kv.Value);
}
