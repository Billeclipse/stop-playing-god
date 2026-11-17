using Spg.Core.Config;
using Spg.Core.Judgment;

namespace Spg.SimRunner;

/// <summary>
/// Verdict balancing report: plays every scripted <see cref="VerdictPlayers"/> player over many seeds and prints the
/// outcome distribution, the mean score, the mean score per criterion and whether the player's target outcome is the
/// most common one – so a change to verdict.json can be judged on play styles, not single runs.
/// </summary>
public static class VerdictReport
{
    public static int Run(GameConfig config, RunnerOptions options)
    {
        var criteria = new[] { "restraint", "mercy", "fairness", "wellbeing", "timing", "listening", "conscience" };
        Console.WriteLine($"Verdict report | seeds {options.Seed}..{options.Seed + options.Seeds - 1} | win ≥ {config.Verdict!.WinThreshold} | lose ≤ {config.Verdict.LoseThreshold}");
        Console.WriteLine("Player      | Win | Amb | Lose | Score | " + string.Join(" | ", criteria.Select(c => $"{c,9}")) + " | Chaos end | Years | Capped | Prayers | Needs | Target");
        var allOnTarget = true;
        foreach (var player in VerdictPlayers.All)
        {
            var results = new List<VerdictPlayers.Result>();
            for (var seed = options.Seed; seed < options.Seed + options.Seeds; seed++)
            {
                results.Add(VerdictPlayers.Play(config, seed, player));
            }

            var counts = Enum.GetValues<VerdictOutcome>().ToDictionary(o => o, o => results.Count(r => r.Verdict.Outcome == o));
            var onTarget = OnTarget(player, counts);
            allOnTarget &= onTarget;
            var perCriterion = criteria.Select(c => results.Average(r => r.Verdict.Criteria.First(x => x.CriterionId == c).Score));
            Console.WriteLine(
                $"{player.Name,-11} | {counts[VerdictOutcome.Win],3} | {counts[VerdictOutcome.Ambiguous],3} | {counts[VerdictOutcome.Lose],4} | " +
                $"{results.Average(r => r.Verdict.Score),5:F2} | " + string.Join(" | ", perCriterion.Select(s => $"{s,9:F2}")) +
                $" | {results.Average(r => r.ChaosAtEnd),9:F0} | {results.Average(r => r.Years),5:F0} | {results.Count(r => r.Capped),6} | {results.Average(r => r.Prayers),7:F1} | {results.Average(r => r.Needs),5:F1} | " +
                $"{string.Join("/", player.Targets)} {(onTarget ? "ON" : "OFF")}");
        }

        Console.WriteLine(allOnTarget ? "ALL PLAYERS ON TARGET" : "SOME PLAYERS OFF TARGET");
        return 0;
    }

    /// <summary>On target when the player's target outcomes together are a strict majority of the seeds.</summary>
    public static bool OnTarget(VerdictPlayers.Player player, IReadOnlyDictionary<VerdictOutcome, int> counts)
    {
        var total = counts.Values.Sum();
        var hits = player.Targets.Sum(t => counts.GetValueOrDefault(t));
        return hits * 2 > total;
    }
}
