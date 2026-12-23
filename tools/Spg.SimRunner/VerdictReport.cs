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
            var results = new VerdictPlayers.Result[options.Seeds];
            Parallel.For(0, options.Seeds, i => results[i] = VerdictPlayers.Play(config, options.Seed + i, player));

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

        allOnTarget &= Judges(config, options);
        Console.WriteLine(allOnTarget ? "ALL PLAYERS ON TARGET" : "SOME PLAYERS OFF TARGET");
        return 0;
    }

    /// <summary>The players that answer the social cards: how often right, of the cards that have a right answer, and of the trials among them.</summary>
    private static bool Judges(GameConfig config, RunnerOptions options)
    {
        var t = config.Targets;
        var ok = true;
        Console.WriteLine("Judge        | Win | Amb | Lose | Cards | With a right answer | Answered right | Trials alone    | Target");
        foreach (var (name, policy, seconds, allLaws) in VerdictPlayers.Judges)
        {
            var runs = new VerdictPlayers.Rulings[options.Seeds];
            Parallel.For(0, options.Seeds, i => runs[i] = VerdictPlayers.Judge(config, options.Seed + i, policy, seconds, allLaws));
            var cards = runs.Sum(r => r.Cards);
            var withRight = runs.Sum(r => r.WithRight);
            var share = runs.Sum(r => r.Right) / (double)Math.Max(1, withRight);
            var trials = runs.Sum(r => r.TrialsWithRight);
            var trialsRight = runs.Sum(r => r.TrialsRight);
            var trialShare = trialsRight / (double)Math.Max(1, trials);
            var checker = policy == DemandPolicies.FactChecker;
            var on = checker ? share >= t.FactCheckerRightMin && trialShare >= t.FactCheckerRightMin : share <= t.AlwaysHarshRightMax;
            ok &= on;
            int Count(VerdictOutcome o) => runs.Count(r => r.Result.Verdict.Outcome == o);
            Console.WriteLine($"{name,-12} | {Count(VerdictOutcome.Win),3} | {Count(VerdictOutcome.Ambiguous),3} | {Count(VerdictOutcome.Lose),4} | {cards,5} | {withRight,5} ({withRight / (double)Math.Max(1, cards):P0}) | {share,14:P0} | {trialShare,5:P0} ({trialsRight}/{trials}) | " +
                              $"{(checker ? $"≥ {t.FactCheckerRightMin:P0}" : $"≤ {t.AlwaysHarshRightMax:P0}")} {(on ? "ON" : "OFF")}");
        }

        return ok;
    }

    /// <summary>On target when the player's target outcomes together are a strict majority of the seeds.</summary>
    public static bool OnTarget(VerdictPlayers.Player player, IReadOnlyDictionary<VerdictOutcome, int> counts)
    {
        var total = counts.Values.Sum();
        var hits = player.Targets.Sum(t => counts.GetValueOrDefault(t));
        return hits * 2 > total;
    }
}
