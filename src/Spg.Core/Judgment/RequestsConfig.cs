namespace Spg.Core.Judgment;

/// <summary>
/// Listening: how the judged player answered what was asked of them. Requests are log records of one kind, tagged as
/// deserved or undeserved by the host game and as granted when the player said yes.
/// </summary>
public sealed record RequestsConfig
{
    public required double Weight { get; init; }

    /// <summary>Log kind of a request (granted or not).</summary>
    public required string RequestKind { get; init; }

    public required string GrantedTag { get; init; }

    public required string DeservedTag { get; init; }

    public required string UndeservedTag { get; init; }

    /// <summary>Score lost when every undeserved request was granted (2 makes "yes to everything" as bad as "no to everything").</summary>
    public required double UndeservedPenalty { get; init; }

    /// <summary>
    /// Score gained when every undeserved request was refused (or left unanswered). Well below 1 on purpose: a right
    /// "no" counts for the player, but a player who refuses everything has not judged anything.
    /// </summary>
    public required double RefusedCredit { get; init; }

    /// <summary>With fewer requests than this the criterion abstains (weight 0): there is nothing to judge.</summary>
    public required int MinRequests { get; init; }

    public required string AnsweredText { get; init; }

    public required string IndulgedText { get; init; }

    public required string DeafText { get; init; }

    /// <summary>Undeserved requests the player rightly turned away.</summary>
    public required string RefusedText { get; init; }
}
