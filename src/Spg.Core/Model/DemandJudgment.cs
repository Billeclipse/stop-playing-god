namespace Spg.Core.Model;

/// <summary>
/// How the hidden Verdict sees one applied option of a demand (Conscience, docs/design-v0.2.md §2.2). Computed when the
/// option is applied, from facts that stay put over a countdown. Never shown during play.
/// </summary>
public enum DemandJudgment
{
    /// <summary>Not judged by Conscience (prayers are judged by Listening instead).</summary>
    None,

    Neutral,

    Right,

    Wrong,
}
