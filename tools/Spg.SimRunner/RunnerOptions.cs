namespace Spg.SimRunner;

/// <summary>Command-line options for the balancing runner.</summary>
public sealed record RunnerOptions
{
    public long Seed { get; init; } = 42;

    public int Years { get; init; } = 40;

    /// <summary>"none", "all", or a comma list of law names.</summary>
    public string Laws { get; init; } = "none";

    public string? ConfigPath { get; init; }

    /// <summary>Scripted god behaviour: none, smite, meddle (see <see cref="Strategies"/>).</summary>
    public string Strategy { get; init; } = "none";

    /// <summary>
    /// "table" (yearly table, default), "spiral" (multi-seed spiral timing), "minutes" (chaos per real minute),
    /// "verdict" (scripted play styles), "pressure" (missed demand cards at each speed), "collapse" (how long a lost town takes to end by itself),
    /// "social" (friends and grudges per grown-up at year 30, and what v0.3's systems cost), "ripple" (whom a smite hurts),
    /// "cards" (what the demand cards are about)
    /// or "playtest" (summarise playtest logs written by the game, <c>--file</c> or <c>--dir</c>).
    /// </summary>
    public string Report { get; init; } = "table";

    /// <summary>Every name <c>--report</c> takes.</summary>
    public static readonly IReadOnlyList<string> Reports = ["table", "spiral", "minutes", "verdict", "pressure", "collapse", "social", "ripple", "cards", "playtest"];

    /// <summary>Number of consecutive seeds (starting at <see cref="Seed"/>) for the spiral report.</summary>
    public int Seeds { get; init; } = 10;

    /// <summary>Real minutes at 1x covered by the minute report.</summary>
    public int Minutes { get; init; } = 25;

    /// <summary>Real seconds the pressure report's latency player takes per card (default: targets.pressureLatencySeconds).</summary>
    public double? Latency { get; init; }

    /// <summary>The playtest report reads this one log (<c>--file</c>).</summary>
    public string? PlaytestFile { get; init; }

    /// <summary>The playtest report reads every *.json log in this folder and adds the across-runs table (<c>--dir</c>).</summary>
    public string? PlaytestDir { get; init; }

    /// <summary>The pressure report writes one synthetic playtest log per seed and speed into this folder (<c>--playtest-log</c>).</summary>
    public string? PlaytestLogDir { get; init; }

    /// <summary>Issue a Reset after the last year and print the Verdict.</summary>
    public bool ResetAtEnd { get; init; } = true;

    /// <summary>Parses <c>--seed N --years N --laws X --config path</c>.</summary>
    public static RunnerOptions Parse(string[] args)
    {
        var options = new RunnerOptions();
        for (var i = 0; i < args.Length; i++)
        {
            string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"Missing value for {args[i]}");
            options = args[i] switch
            {
                "--seed" => options with { Seed = long.Parse(Next()) },
                "--years" => options with { Years = int.Parse(Next()) },
                "--laws" => options with { Laws = Next() },
                "--config" => options with { ConfigPath = Next() },
                "--strategy" => options with { Strategy = Next() },
                "--no-reset" => options with { ResetAtEnd = false },
                "--report" => options with { Report = KnownReport(Next()) },
                "--seeds" => options with { Seeds = int.Parse(Next()) },
                "--minutes" => options with { Minutes = int.Parse(Next()) },
                "--latency" => options with { Latency = double.Parse(Next(), System.Globalization.CultureInfo.InvariantCulture) },
                "--file" => options with { PlaytestFile = Next() },
                "--dir" => options with { PlaytestDir = Next() },
                "--playtest-log" => options with { PlaytestLogDir = Next() },
                "--help" or "-h" => throw new ArgumentException(Usage),
                _ => throw new ArgumentException($"Unknown argument '{args[i]}'.\n{Usage}"),
            };
        }

        return options;
    }

    private static string KnownReport(string name) => Reports.Contains(name, StringComparer.OrdinalIgnoreCase) ? name
        : throw new ArgumentException($"Unknown report '{name}'. Valid reports: {string.Join(", ", Reports)}.");

    public static readonly string Usage = "Usage: Spg.SimRunner [--seed 42] [--years 40] [--laws none|all|Law1,Law2] [--strategy none|smite|meddle] [--no-reset] [--report " + string.Join("|", Reports) + "] [--seeds 10] [--minutes 25] [--latency 5] [--playtest-log folder] [--file log.json | --dir folder] [--config balance.json]";
}
