using Spg.Core;
using Spg.Core.Config;
using Spg.Core.Model;
using Spg.Core.World;

namespace Spg.SimRunner;

/// <summary>
/// Pacing report: what a player sees each real minute at 1x. Runs several seeds and prints the median per minute
/// of population, food per villager, hunger, happiness, crowding (people per house as residents live it, average
/// family size, share of houses over capacity, houses and free plots left) and chaos (plus the chaos range across seeds), so a flat opening or a
/// late spike is obvious at a glance.
/// </summary>
public static class MinuteReport
{
    public static int Run(GameConfig config, RunnerOptions options)
    {
        var minutes = options.Minutes;
        var samples = new List<Sample[]>();
        for (var seed = options.Seed; seed < options.Seed + options.Seeds; seed++)
        {
            samples.Add(Measure(config, seed, options, minutes));
        }

        Console.WriteLine($"Minute report | seeds {options.Seed}..{options.Seed + options.Seeds - 1} | laws {options.Laws} | strategy {options.Strategy} | " +
                          $"1x = {config.Targets.TicksPerSecondAt1x} ticks/s | medians across seeds");
        Console.WriteLine(" Min | Year |  Pop | Food/pop | Hunger | Hungry% | Happy | Broken/min | Occ/res | Family | Over% | Houses | Free plots | Chaos | Chaos range");
        for (var m = 0; m < minutes; m++)
        {
            var at = samples.Select(s => s[m]).ToList();
            var chaos = at.Select(s => s.Chaos).ToList();
            Console.WriteLine(
                $"{m + 1,4} | {Median(at.Select(s => s.Year)),4:F1} | {Median(at.Select(s => (double)s.Population)),4:F0} | " +
                $"{Median(at.Select(s => s.FoodPerVillager)),8:F1} | {Median(at.Select(s => s.Hunger)),6:F1} | {Median(at.Select(s => s.HungryShare * 100)),7:F0} | {Median(at.Select(s => s.Happiness)),5:F1} | " +
                $"{Median(at.Select(s => (double)s.LawsBroken)),10:F0} | {Median(at.Select(s => s.OccupancyPerResident)),7:F1} | {Median(at.Select(s => s.FamilySize)),6:F1} | " +
                $"{Median(at.Select(s => s.OverCapacityShare * 100)),5:F0} | {Median(at.Select(s => (double)s.Houses)),6:F0} | {Median(at.Select(s => (double)s.FreePlots)),10:F0} | " +
                $"{Median(chaos),5:F1} | {chaos.Min(),5:F0}-{chaos.Max(),-5:F0}");
        }

        return 0;
    }

    /// <summary>State at the end of each real minute at 1x for one seed (a run that ended repeats its last sample).</summary>
    public static Sample[] Measure(GameConfig config, long seed, RunnerOptions options, int minutes)
    {
        var sim = new Simulation(config, seed);
        LawSetup.Apply(sim, options.Laws);
        var strategy = Strategies.Create(options.Strategy);
        var ticksPerMinute = (long)Math.Round(config.Targets.TicksPerSecondAt1x * 60);
        var result = new Sample[minutes];
        var brokenBefore = 0;
        for (var m = 0; m < minutes; m++)
        {
            for (long t = 0; t < ticksPerMinute && !sim.State.RunEnded; t++)
            {
                strategy(sim);
                sim.Tick();
            }

            var v = sim.State.Villagers;
            var occupancy = HouseChoice.Occupancy(sim.State);
            var housed = occupancy.Values.Sum();
            result[m] = new Sample(
                sim.State.Tick / (double)sim.Clock.TicksPerYear,
                v.Count,
                v.Count == 0 ? 0 : sim.State.Food / v.Count,
                v.Count == 0 ? 0 : v.Average(x => x.Needs.Hunger),
                v.Count == 0 ? 0 : v.Count(x => x.Needs.Hunger >= HungryLevel) / (double)v.Count,
                v.Count == 0 ? 0 : v.Average(x => x.Needs.Happiness),
                sim.State.Stats.LawsBroken - brokenBefore,
                housed == 0 ? 0 : occupancy.Values.Sum(o => (double)o * o) / housed,
                AverageFamilySize(sim),
                sim.State.Houses.Count == 0 ? 0 : sim.State.Houses.Count(h => occupancy[h.Id] > h.Capacity) / (double)sim.State.Houses.Count,
                sim.State.Houses.Count,
                FreePlots(sim),
                sim.State.Chaos);
            brokenBefore = sim.State.Stats.LawsBroken;
        }

        return result;
    }

    /// <summary>
    /// Average size of a family: a couple living together plus their children at home who can't live alone yet
    /// (0 if there are no couples).
    /// </summary>
    public static double AverageFamilySize(Simulation sim)
    {
        var ctx = sim.Context;
        var sizes = new List<int>();
        foreach (var woman in sim.State.Villagers)
        {
            var man = ctx.FindVillager(woman.PartnerId);
            if (woman.Sex != Sex.Female || man is null || woman.HomeId is null || man.HomeId != woman.HomeId)
            {
                continue;
            }

            sizes.Add(2 + sim.State.Villagers.Count(c => c.HomeId == woman.HomeId && !Households.CanLiveAlone(ctx, c) &&
                                                         (c.MotherId == woman.Id || c.FatherId == man.Id)));
        }

        return sizes.Count == 0 ? 0 : sizes.Average();
    }

    /// <summary>Hunger at or above which a villager counts as "hungry" in the report.</summary>
    public const double HungryLevel = 60;

    private static double Median(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(x => x).ToList();
        return sorted[sorted.Count / 2];
    }

    /// <summary>One sample of the town at a minute boundary.</summary>
    public readonly record struct Sample(
        double Year, int Population, double FoodPerVillager, double Hunger, double HungryShare, double Happiness, int LawsBroken,
        double OccupancyPerResident, double FamilySize, double OverCapacityShare, int Houses, int FreePlots, double Chaos);

    /// <summary>House plots nobody has built on (nor is building on) yet: how much valley is left.</summary>
    public static int FreePlots(Simulation sim) =>
        sim.Layout.HousePlots.Count - sim.State.Houses.Count - (sim.State.Construction is null ? 0 : 1);
}
