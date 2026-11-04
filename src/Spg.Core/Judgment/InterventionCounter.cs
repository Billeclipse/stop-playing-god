namespace Spg.Core.Judgment;

/// <summary>
/// The one definition of "how many times did the player act": player records of an intervention kind, where
/// several records of the same kind in the same tick (one decree changing three laws) are one act. Used by the
/// Restraint criterion and by the run summary, so the Verdict screen and the reasons always agree.
/// </summary>
public static class InterventionCounter
{
    /// <summary>The acts, one representative record per (tick, kind).</summary>
    public static IReadOnlyList<ActionRecord> Acts(ActionLog log, IReadOnlyCollection<string> kinds) =>
        log.BySource(ActionSource.Player)
            .Where(r => kinds.Contains(r.Kind))
            .GroupBy(r => (r.Tick, r.Kind))
            .Select(g => g.First())
            .ToList();

    public static int Count(ActionLog log, IReadOnlyCollection<string> kinds) => Acts(log, kinds).Count;
}
