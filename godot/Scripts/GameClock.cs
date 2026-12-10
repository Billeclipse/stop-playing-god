namespace StopPlayingGod;

/// <summary>
/// Game time for the presentation, in in-game hours (D93): Core's tick plus the fraction of the next hour already
/// accumulated. Effects, emotes and flashes live by it instead of by real seconds, so they freeze while paused, run
/// faster at 4× and never outlive what they show (D91's smoke that lingered over a rebuilt house). <see cref="Main"/>
/// advances it once per frame; the layers only read it. Owned by Main – not a static.
/// </summary>
public sealed class GameClock
{
    /// <summary>Game hours since the world began (fractional).</summary>
    public double Now { get; private set; }

    /// <summary>Game hours that passed this frame (0 while paused; never negative).</summary>
    public float Delta { get; private set; }

    /// <summary>Moves the clock to <paramref name="now"/>; a step backwards (a new world) is a reset with no delta.</summary>
    public void Advance(double now)
    {
        Delta = now > Now ? (float)(now - Now) : 0;
        Now = now;
    }

    /// <summary>A new world: the clock starts again at <paramref name="now"/>.</summary>
    public void Restart(double now)
    {
        Now = now;
        Delta = 0;
    }
}
