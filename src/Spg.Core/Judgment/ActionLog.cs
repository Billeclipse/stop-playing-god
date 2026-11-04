namespace Spg.Core.Judgment;

/// <summary>
/// Append-only history of what the player did and the key things the world did in response. The Verdict is
/// computed from this log alone (plus a few run metrics), which is what makes it explainable.
/// </summary>
public sealed class ActionLog
{
    /// <summary>All records in the order they happened. Public setter only for serialization.</summary>
    public List<ActionRecord> Records { get; set; } = new();

    public void Record(ActionRecord record) => Records.Add(record);

    public IEnumerable<ActionRecord> OfKind(string kind) => Records.Where(r => r.Kind == kind);

    public IEnumerable<ActionRecord> BySource(ActionSource source) => Records.Where(r => r.Source == source);

    public int Count(string kind) => Records.Count(r => r.Kind == kind);
}
