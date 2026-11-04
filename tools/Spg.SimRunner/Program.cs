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
var sim = new Simulation(config, options.Seed);
LawSetup.Apply(sim, options.Laws);

var births = 0;
var deaths = 0;
sim.Events.Subscribe<VillagerBorn>(_ => births++);
sim.Events.Subscribe<VillagerDied>(_ => deaths++);
var yearly = new YearlyCounters(sim);

Console.WriteLine($"{CoreInfo.GameName} SimRunner v{CoreInfo.Version} | seed {options.Seed} | years {options.Years} | laws {options.Laws}");
Console.WriteLine(YearlyCounters.Header);

var watch = Stopwatch.StartNew();
var ticksPerYear = sim.Clock.TicksPerYear;
for (var year = 1; year <= options.Years && !sim.State.RunEnded; year++)
{
    sim.Run(ticksPerYear);
    Console.WriteLine(yearly.Row(year, births, deaths));
    births = 0;
    deaths = 0;
}

var s = sim.State.Stats;
Console.WriteLine();
Console.WriteLine($"Final population {sim.State.Population}, peak {s.PeakPopulation}, births {s.Births}, deaths {s.Deaths}, houses built {s.HousesBuilt}, couples {s.CouplesFormed}");
Console.WriteLine("Deaths by cause: " + string.Join(", ", s.DeathsByCause.OrderBy(kv => kv.Key).Select(kv => $"{kv.Key}={kv.Value}")));
Console.WriteLine($"Simulated {sim.State.Tick} ticks in {watch.Elapsed.TotalSeconds:F1}s");
return 0;
