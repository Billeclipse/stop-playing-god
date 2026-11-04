namespace Spg.SimRunner;

/// <summary>Command-line options for the balancing runner.</summary>
public sealed record RunnerOptions
{
    public long Seed { get; init; } = 42;

    public int Years { get; init; } = 40;

    /// <summary>"none", "all", or a comma list of law names.</summary>
    public string Laws { get; init; } = "none";

    public string? ConfigPath { get; init; }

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
                "--help" or "-h" => throw new ArgumentException(Usage),
                _ => throw new ArgumentException($"Unknown argument '{args[i]}'.\n{Usage}"),
            };
        }

        return options;
    }

    public const string Usage = "Usage: Spg.SimRunner [--seed 42] [--years 40] [--laws none|all|Law1,Law2] [--config balance.json]";
}
