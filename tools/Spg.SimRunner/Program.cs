using System.Diagnostics;
using System.Globalization;
using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.SimRunner;

CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

RunnerOptions options;
try
{
    options = RunnerOptions.Parse(args);
}
catch (Exception ex) when (ex is ArgumentException or FormatException or OverflowException)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}

var config = options.ConfigPath is null ? ConfigLoader.LoadDefault() : ConfigLoader.LoadFile(options.ConfigPath);
if (string.Equals(options.Report, "spiral", StringComparison.OrdinalIgnoreCase))
{
    return SpiralReport.Run(config, options);
}

if (string.Equals(options.Report, "minutes", StringComparison.OrdinalIgnoreCase))
{
    return MinuteReport.Run(config, options);
}

if (string.Equals(options.Report, "verdict", StringComparison.OrdinalIgnoreCase))
{
    return VerdictReport.Run(config, options);
}

if (string.Equals(options.Report, "pressure", StringComparison.OrdinalIgnoreCase))
{
    return PressureReport.Report(config, options);
}

if (string.Equals(options.Report, "playtest", StringComparison.OrdinalIgnoreCase))
{
    return PlaytestReport.Run(config, options);
}

if (string.Equals(options.Report, "collapse", StringComparison.OrdinalIgnoreCase))
{
    return CollapseReport.Run(config, options);
}

if (string.Equals(options.Report, "social", StringComparison.OrdinalIgnoreCase))
{
    return SocialReport.Run(config, options);
}

if (string.Equals(options.Report, "ripple", StringComparison.OrdinalIgnoreCase))
{
    return RippleReport.Run(config, options);
}

if (string.Equals(options.Report, "cards", StringComparison.OrdinalIgnoreCase))
{
    return CardReport.Run(config, options);
}

var sim = new Simulation(config, options.Seed);
LawSetup.Apply(sim, options.Laws);

var births = 0;
var deaths = 0;
sim.Events.Subscribe<VillagerBorn>(_ => births++);
sim.Events.Subscribe<VillagerDied>(_ => deaths++);
var yearly = new YearlyCounters(sim);
var strategy = Strategies.Create(options.Strategy);

Console.WriteLine($"{CoreInfo.GameName} SimRunner v{CoreInfo.Version} | seed {options.Seed} | years {options.Years} | laws {options.Laws}");
Console.WriteLine(YearlyCounters.Header);

var watch = Stopwatch.StartNew();
var ticksPerYear = sim.Clock.TicksPerYear;
for (var year = 1; year <= options.Years && !sim.State.RunEnded; year++)
{
    for (long t = 0; t < ticksPerYear && !sim.State.RunEnded; t++)
    {
        strategy(sim);
        sim.Tick();
    }

    Console.WriteLine(yearly.Row(year, births, deaths));
    births = 0;
    deaths = 0;
}

var s = sim.State.Stats;
Console.WriteLine();
Console.WriteLine($"Final population {sim.State.Population}, peak {s.PeakPopulation}, births {s.Births}, deaths {s.Deaths}, houses built {s.HousesBuilt}, couples {s.CouplesFormed}");
Console.WriteLine("Deaths by cause: " + string.Join(", ", s.DeathsByCause.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}={kv.Value}")));
Console.WriteLine($"Simulated {sim.State.Tick} ticks in {watch.Elapsed.TotalSeconds:F1}s");

if (options.ResetAtEnd && !sim.State.RunEnded)
{
    sim.Enqueue(new Spg.Core.Commands.ResetCommand());
    sim.Tick();
}

if (sim.Verdict is { } verdict)
{
    Console.WriteLine();
    Console.WriteLine($"VERDICT: {verdict.Outcome} – \"{verdict.Title}\" (hidden score {verdict.Score:F2})");
    foreach (var reason in verdict.Reasons)
    {
        Console.WriteLine($"  - {reason}");
    }

    Console.WriteLine("  criteria: " + string.Join(", ", verdict.Criteria.Select(c => $"{c.CriterionId}={c.Score:F2}x{c.Weight}")));
}
return 0;
