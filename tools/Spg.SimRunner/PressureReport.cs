using Spg.Core;
using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Playtest;

namespace Spg.SimRunner;

/// <summary>
/// Pressure report (docs/design-v0.2.md §7): how many demand cards a human would miss. A scripted latency player keeps
/// the steward's laws and Reset, and handles one card at a time, most urgent first, taking <c>--latency</c> real seconds
/// per card (reading the claim and checking the deciding facts) at each game speed, then answers like
/// <see cref="DemandPolicies.Careful"/>. A card whose countdown ran out before the player reached it is missed. The
/// numbers are a model of attention, not a measurement of players.
/// </summary>
public static class PressureReport
{
    /// <summary>What one run under the latency player came to.</summary>
    /// <param name="Raised">Demands raised, by kind.</param>
    /// <param name="Missed">Demands that timed out before the player reached them, by kind.</param>
    /// <param name="Dropped">Demands that went away unjudged because the people they were about died.</param>
    /// <param name="BusiestMinuteMissShare">Missed share among the demands raised in the real minute with the most demands.</param>
    /// <param name="OpenShareFromMinute">Share of time from <see cref="TargetsConfig.PressureFromMinute"/> with at least one card open.</param>
    /// <param name="OpenTime">Share of time from that minute with 0, 1, 2, 3… cards open.</param>
    /// <param name="Minutes">Real minutes the run lasted at this speed.</param>
    public sealed record Run(Dictionary<string, int> Raised, Dictionary<string, int> Missed, int Dropped, double BusiestMinuteMissShare,
        double OpenShareFromMinute, double[] OpenTime, double Minutes);

    public static int Report(GameConfig config, RunnerOptions options)
    {
        var t = config.Targets;
        var latency = options.Latency ?? t.PressureLatencySeconds;
        var p = config.Presentation;
        Console.WriteLine($"Pressure report | seeds {options.Seed}..{options.Seed + options.Seeds - 1} | {latency:0.#} s per card | " +
                          $"1x = {t.TicksPerSecondAt1x} ticks/s | maxOpen {config.Demands.MaxOpen}");
        Console.WriteLine("Speed   | Demands | per min | Missed | Busiest min | Open ≥1 | Open 0/1/2/3 (from minute " + $"{t.PressureFromMinute:0.#}) | Missed by kind");
        var onTarget = true;
        var logs = new SyntheticLogs(config, options.PlaytestLogDir);
        for (var i = 0; i < p.Speeds.Count; i++)
        {
            var runs = Enumerable.Range(0, options.Seeds).Select(k => Play(config, options.Seed + k, latency, p.Speeds[i], logs.Recorder(options.Seed + k, p.Speeds[i])))
                .ToList();
            logs.Write();
            var raised = runs.Sum(r => r.Raised.Values.Sum());
            var missed = runs.Sum(r => r.Missed.Values.Sum());
            var missShare = raised == 0 ? 0 : missed / (double)raised;
            var busiest = runs.Average(r => r.BusiestMinuteMissShare);
            var open = runs.Average(r => r.OpenShareFromMinute);
            var bands = Enumerable.Range(0, 4).Select(b => runs.Average(r => b < r.OpenTime.Length ? r.OpenTime[b] : 0)).ToList();
            var perMinute = raised / runs.Sum(r => r.Minutes);
            var kinds = runs.SelectMany(r => r.Raised.Keys).Distinct().OrderBy(k => k, StringComparer.Ordinal)
                .Select(k => $"{k} {runs.Sum(r => r.Missed.GetValueOrDefault(k))}/{runs.Sum(r => r.Raised.GetValueOrDefault(k))}");
            Console.WriteLine($"{p.SpeedNames[i],-7} | {raised / (double)runs.Count,7:F1} | {perMinute,7:F2} | {missShare,6:P0} | {busiest,11:P0} | {open,7:P0} | " +
                              $"{string.Join(" / ", bands.Select(b => $"{b:P0}")),-28} | {string.Join(", ", kinds)}");

            var verdicts = Targets(t, p.SpeedNames[i], missShare, busiest, open);
            foreach (var (what, ok) in verdicts)
            {
                Console.WriteLine($"          {what} -> {(ok ? "ON" : "OFF")}");
                onTarget &= ok;
            }
        }

        Console.WriteLine(onTarget ? "PRESSURE ON TARGET" : "PRESSURE OFF TARGET");
        if (options.PlaytestLogDir is { } dir)
        {
            Console.WriteLine($"Wrote {logs.Written} synthetic playtest logs to {Path.GetFullPath(dir)}");
        }

        return 0;
    }

    /// <summary>The targets that apply at one speed, with whether this result meets them.</summary>
    public static List<(string What, bool Ok)> Targets(TargetsConfig t, string speed, double missShare, double busiest, double openShare)
    {
        var list = new List<(string, bool)>();
        if (speed == "Normal")
        {
            list.Add(($"missed {t.PressureNormalMissMin:P0}–{t.PressureNormalMissMax:P0} at Normal", missShare >= t.PressureNormalMissMin && missShare <= t.PressureNormalMissMax));
            list.Add(($"busiest minute missed ≥ {t.PressureBusiestMinuteMissMin:P0} at Normal", busiest >= t.PressureBusiestMinuteMissMin));
            list.Add(($"a card open ≥ {t.PressureOpenShareMin:P0} of the time at Normal", openShare >= t.PressureOpenShareMin));
        }
        else if (speed == "Fast")
        {
            list.Add(($"missed ≥ {t.PressureFastMissMin:P0} at Fast", missShare >= t.PressureFastMissMin));
        }

        return list;
    }

    /// <summary>
    /// Plays one seed under the latency player at <paramref name="speed"/>× Normal. With a <paramref name="playtest"/>
    /// recorder, what the player does is also written as a playtest log (it only observes: the run is the same).
    /// </summary>
    public static Run Play(GameConfig config, long seed, double latencySeconds, double speed, PlaytestRecorder? playtest = null)
    {
        var sim = new Simulation(config, seed);
        var ticksPerSecond = config.Targets.TicksPerSecondAt1x * speed;
        var latencyTicks = Math.Max(1, (long)Math.Round(latencySeconds * ticksPerSecond));
        var ticksPerMinute = ticksPerSecond * 60;
        var fromTick = (long)(config.Targets.PressureFromMinute * config.Targets.TicksPerSecondAt1x * 60);
        var tap = playtest is null ? null : new LatencyPlaytestTap(sim, playtest, ticksPerSecond);

        var raised = new Dictionary<string, int>();
        var missed = new Dictionary<string, int>();
        var raisedInMinute = new Dictionary<int, int>();
        var missedByRaiseMinute = new Dictionary<int, int>();
        var minuteOf = new Dictionary<int, int>();
        var reached = new HashSet<int>();
        sim.Events.Subscribe<DemandRaised>(e =>
        {
            raised[e.Kind] = raised.GetValueOrDefault(e.Kind) + 1;
            var minute = (int)(e.Tick / ticksPerMinute);
            minuteOf[e.DemandId] = minute;
            raisedInMinute[minute] = raisedInMinute.GetValueOrDefault(minute) + 1;
        });
        sim.Events.Subscribe<DemandTimedOut>(e =>
        {
            if (reached.Contains(e.DemandId))
            {
                return;
            }

            missed[e.Kind] = missed.GetValueOrDefault(e.Kind) + 1;
            var minute = minuteOf.GetValueOrDefault(e.DemandId);
            missedByRaiseMinute[minute] = missedByRaiseMinute.GetValueOrDefault(minute) + 1;
        });

        var dropped = 0;
        sim.Events.Subscribe<DemandDropped>(_ => dropped++);

        var openTicks = new long[config.Demands.MaxOpen + 1];
        int? reading = null;
        long readyAt = 0;
        var limit = sim.Clock.TicksPerYear * VerdictPlayers.MaxYears;
        var resetQueued = false;
        while (!sim.State.RunEnded && sim.State.Tick < limit)
        {
            tap?.BetweenTicks();
            VerdictPlayers.Steward(sim);
            if (!resetQueued && sim.State.Chaos >= 88)
            {
                sim.Enqueue(new ResetCommand());
                resetQueued = true;
            }

            var open = sim.State.Demands.Open;
            if (reading is { } id && sim.State.Tick >= readyAt)
            {
                if (sim.State.Demands.Find<Demand>(id) is { } card)
                {
                    reached.Add(id);
                    if (DemandPolicies.Careful(sim, card) is { } option)
                    {
                        tap?.Decided(id);
                        sim.Enqueue(new AnswerDemandCommand(id, option));
                    }
                }

                reading = null;
            }

            if (reading is { } current && sim.State.Demands.Find<Demand>(current) is null)
            {
                reading = null; // it ran out while being read
            }

            if (reading is null)
            {
                var next = open.Where(d => !reached.Contains(d.Id)).OrderBy(d => d.ExpiresTick).ThenBy(d => d.Id).FirstOrDefault();
                if (next is not null)
                {
                    reading = next.Id;
                    readyAt = sim.State.Tick + latencyTicks;
                    tap?.Reading(next);
                }
            }

            if (sim.State.Tick >= fromTick)
            {
                openTicks[Math.Min(open.Count, openTicks.Length - 1)]++;
            }

            sim.Tick();
        }

        tap?.End();
        var counted = openTicks.Sum();
        var shares = openTicks.Select(n => counted == 0 ? 0 : n / (double)counted).ToArray();
        var busiest = raisedInMinute.Count == 0 ? -1 : raisedInMinute.OrderByDescending(kv => kv.Value).ThenBy(kv => kv.Key).First().Key;
        var busiestShare = busiest < 0 ? 0 : missedByRaiseMinute.GetValueOrDefault(busiest) / (double)raisedInMinute[busiest];
        return new Run(raised, missed, dropped, busiestShare, 1 - shares[0], shares, sim.State.Tick / ticksPerMinute);
    }
}
