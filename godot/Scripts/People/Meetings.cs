using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Two people who fight are brought together first (QA B02): Core lets families fight from wherever they are, and dust
/// between two people half a town apart shows something untrue. One waits where Core has them, the other hurries over; only
/// when both stand within <see cref="TogetherTiles"/> does it show. Who can't make it in time shows nothing.
/// </summary>
public sealed class Meetings
{
    /// <summary>At most this far apart, two people are seen to fight each other.</summary>
    public const float TogetherTiles = 2;

    /// <summary>Whoever comes stops this far beside the other.</summary>
    private const float BesideTiles = 0.8f;

    /// <summary>Game hours they have; later the fight is old news.</summary>
    private const float LimitHours = 24;

    private readonly List<Meeting> _open = new();

    /// <summary>A new world: nobody is waited for.</summary>
    public void Clear() => _open.Clear();

    /// <summary>
    /// Sends one of them to the other; <paramref name="together"/> gets the spot between them once they stand there, and
    /// they stay <paramref name="hours"/> more.
    /// </summary>
    public void Begin(Walker a, Walker b, float hours, Action<Vector2> together)
    {
        // Whoever is already needed somewhere (a card, a theft, another fight) stays; the other one comes.
        var (host, guest) = IsNeeded(a) && !IsNeeded(b) ? (a, b) : (b, a);
        if (!IsNeeded(host))
        {
            host.Target = host.Wanted;
        }

        _open.Add(new Meeting(host, guest, hours, together) { Left = LimitHours });
    }

    /// <summary>After this frame's steps: who has met, who has run out of time, who still has to set out.</summary>
    public void Step(float hours, float tileSize)
    {
        if (hours <= 0)
        {
            return;
        }

        for (var i = 0; i < _open.Count; i++)
        {
            var m = _open[i];
            m.Left -= hours;
            var standing = !m.Host.Moving && !m.Guest.Moving && m.Host.Position == m.Host.Target && m.Guest.Position == m.Guest.Target;
            if (standing && m.Host.Position.DistanceTo(m.Guest.Position) <= TogetherTiles * tileSize)
            {
                _open.RemoveAt(i--);
                Stay(m.Host, m.Hours);
                Stay(m.Guest, m.Hours);
                m.Together((m.Host.Position + m.Guest.Position) / 2);
            }
            else if (m.Left <= 0)
            {
                _open.RemoveAt(i--);
                Release(m.Host);
                Release(m.Guest);
            }
            else
            {
                Stay(m.Host, m.Left);
                Stay(m.Guest, m.Left);
                if (m.Guest.WhenThere is null && !IsBusyBefore(m.Guest, i))
                {
                    var side = m.Guest.Position.X < m.Host.Target.X ? -1 : 1;
                    m.Guest.Target = m.Host.Target + new Vector2(side * BesideTiles * tileSize, 0);
                }
            }
        }
    }

    /// <summary>Someone died: whoever waited for them goes back to their day.</summary>
    public void Drop(Walker gone)
    {
        for (var i = _open.Count - 1; i >= 0; i--)
        {
            var m = _open[i];
            if (m.Host == gone || m.Guest == gone)
            {
                _open.RemoveAt(i);
                Release(m.Host);
                Release(m.Guest);
            }
        }
    }

    private bool IsNeeded(Walker w) => w.IsSubject || w.WhenThere is not null || IsBusyBefore(w, _open.Count);

    /// <summary>Is <paramref name="w"/> in one of the first <paramref name="count"/> meetings? The earlier one goes first.</summary>
    private bool IsBusyBefore(Walker w, int count)
    {
        for (var i = 0; i < count; i++)
        {
            if (_open[i].Host == w || _open[i].Guest == w)
            {
                return true;
            }
        }

        return false;
    }

    private static void Stay(Walker w, float hours)
    {
        w.Called = true;
        w.Stay = hours;
        w.Activity = Activity.Idle; // out of doors, also when Core has them asleep
    }

    private void Release(Walker w)
    {
        if (w.WhenThere is null && !IsBusyBefore(w, _open.Count))
        {
            w.Called = false;
            w.Stay = 0;
        }
    }

    private sealed record Meeting(Walker Host, Walker Guest, float Hours, Action<Vector2> Together)
    {
        public float Left { get; set; }
    }
}
