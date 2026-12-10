using Godot;

namespace StopPlayingGod;

/// <summary>
/// The fixed pool of effect particles (D93). It never grows: when it is full a new particle is dropped, so a storm of
/// fires at 4× cannot allocate or slow the frame. Ages particles by game hours and remembers the most it ever held at
/// once (LongRun reports it).
/// </summary>
public sealed class FxPool(int capacity)
{
    public const int NoOwner = -1;

    private readonly FxParticle[] _items = new FxParticle[capacity];
    private int _cursor;

    public int Capacity => _items.Length;

    /// <summary>Live particles after the last <see cref="Step"/> or spawn.</summary>
    public int Active { get; private set; }

    /// <summary>The most particles alive at once since the pool was made.</summary>
    public int Peak { get; private set; }

    public ReadOnlySpan<FxParticle> Items => _items;

    /// <summary>Adds a particle if a slot is free; false (and nothing changes) when the pool is full.</summary>
    public bool Spawn(Vector2 position, Vector2 velocity, float hours, FxLook look, int owner = NoOwner)
    {
        if (Active >= _items.Length || hours <= 0)
        {
            return false;
        }

        for (var n = 0; n < _items.Length; n++)
        {
            _cursor = (_cursor + 1) % _items.Length;
            if (_items[_cursor].Life <= 0)
            {
                _items[_cursor] = new FxParticle { Position = position, Velocity = velocity, Life = hours, MaxLife = hours, Look = look, Owner = owner };
                Active++;
                Peak = Math.Max(Peak, Active);
                return true;
            }
        }

        return false;
    }

    /// <summary>Ages and moves every particle by <paramref name="hours"/> of game time (0 while paused: nothing moves).</summary>
    public void Step(float hours)
    {
        if (hours <= 0 || Active == 0)
        {
            return;
        }

        var active = 0;
        for (var i = 0; i < _items.Length; i++)
        {
            ref var p = ref _items[i];
            if (p.Life <= 0)
            {
                continue;
            }

            p.Life -= hours;
            p.Position += p.Velocity * hours;
            if (p.Life > 0)
            {
                active++;
            }
        }

        Active = active;
    }

    /// <summary>Ends every particle made by <paramref name="owner"/> (a plot that was built on again).</summary>
    public void Kill(int owner)
    {
        for (var i = 0; i < _items.Length; i++)
        {
            if (_items[i].Life > 0 && _items[i].Owner == owner)
            {
                _items[i].Life = 0;
                Active--;
            }
        }
    }

    /// <summary>How many live particles <paramref name="owner"/> made.</summary>
    public int CountOwnedBy(int owner)
    {
        var count = 0;
        foreach (var p in _items)
        {
            if (p.Life > 0 && p.Owner == owner)
            {
                count++;
            }
        }

        return count;
    }

    public void Clear()
    {
        Array.Clear(_items);
        Active = 0;
    }
}
