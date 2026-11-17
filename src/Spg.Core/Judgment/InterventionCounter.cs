namespace Spg.Core.Judgment;

/// <summary>
/// The one definition of "how many times did the player act": every player record of an intervention kind counts,
/// except kinds listed as *merging* (decrees), whose records with the same decision key (one decree changing three
/// laws) are one act. Used by the Restraint criterion and by the run summary, so the Verdict screen and the reasons
/// always agree. Ten blessings while paused are ten acts.
/// </summary>
public static class InterventionCounter
{
    /// <summary>The acts: one record per merged decision, every other record as is.</summary>
    public static IReadOnlyList<ActionRecord> Acts(ActionLog log, IReadOnlyCollection<string> kinds, IReadOnlyCollection<string> mergingKinds)
    {
        var acts = new List<ActionRecord>();
        var seen = new HashSet<(string Kind, long Decision)>();
        foreach (var r in log.BySource(ActionSource.Player))
        {
            if (!kinds.Contains(r.Kind))
            {
                continue;
            }

            if (!mergingKinds.Contains(r.Kind) || seen.Add((r.Kind, r.DecisionKey)))
            {
                acts.Add(r);
            }
        }

        return acts;
    }

    public static int Count(ActionLog log, IReadOnlyCollection<string> kinds, IReadOnlyCollection<string> mergingKinds) =>
        Acts(log, kinds, mergingKinds).Count;
}
