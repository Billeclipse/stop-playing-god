namespace Spg.Playtest;

/// <summary>
/// The fixed words the log uses for kinds, tags, markers and inspection paths. One list, so the host that writes a log
/// and the analyzer that reads it can never disagree on a spelling.
/// </summary>
public static class PlaytestNames
{
    public const string Prayer = "prayer";
    public const string Trial = "trial";
    public const string Strangers = "strangers";
    public const string Confession = "confession";
    public const string Feud = "feud";
    public const string Ringleader = "ringleader";
    public const string Prophet = "prophet";

    /// <summary>Conscience tags of an applied option (hidden during play; only the log and the summary hold them).</summary>
    public const string Right = "right";
    public const string Wrong = "wrong";
    public const string Neutral = "neutral";

    /// <summary>Listening tags of a prayer: a real need or a whim.</summary>
    public const string Need = "need";
    public const string Whim = "whim";

    /// <summary>Not judged (no tag known).</summary>
    public const string None = "none";

    /// <summary>Marker keys: good tension, too much / unfair, bored / nothing to do.</summary>
    public const string MarkGood = "good";
    public const string MarkTooMuch = "tooMuch";
    public const string MarkBored = "bored";

    /// <summary>How a villager came to be inspected.</summary>
    public const string ByMap = "map";
    public const string ByBoard = "board";
    public const string ByFind = "find";
    public const string Deselect = "deselect";

    /// <summary>How a run ended.</summary>
    public const string EndReset = "reset";
    public const string EndDiedOut = "died out";
    public const string EndQuit = "quit";

    /// <summary>
    /// The tag of an applied option: a prayer is judged need / whim (<paramref name="deserved"/>), every other kind by
    /// its Conscience judgment (<paramref name="judgment"/>, e.g. "Right"), lower-cased; "none" when unjudged.
    /// </summary>
    public static string Tag(string? judgment, bool? deserved)
    {
        if (deserved is { } d)
        {
            return d ? Need : Whim;
        }

        return judgment?.ToLowerInvariant() switch
        {
            Right => Right,
            Wrong => Wrong,
            Neutral => Neutral,
            _ => None,
        };
    }

    /// <summary>What a marker key means, in words ("too much").</summary>
    public static string MarkerText(string marker) => marker switch
    {
        MarkGood => "good tension",
        MarkTooMuch => "too much",
        MarkBored => "bored",
        _ => marker,
    };
}
