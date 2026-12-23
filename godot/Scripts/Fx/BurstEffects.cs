using Godot;

namespace StopPlayingGod;

/// <summary>
/// The god's one-shot effects (D93): lightning, flash, dust and sparks for Smite; golden sparkles falling for Bless; a
/// column of light and rising motes for Inspire. At most <see cref="MaxBursts"/> at once (the oldest gives way), each
/// lasting a fixed number of game hours.
/// </summary>
public sealed class BurstEffects(FxKit kit)
{
    public const int MaxBursts = 16;
    private const float SmiteHours = 6;
    private const float BoltHours = 2.4f;
    private const float FlashHours = 1.5f;
    private const float BlessHours = 10;
    private const float InspireHours = 10;
    private const float DecreeHours = 5;
    private const float DecreeHaloScale = 14;
    private const float DecreeParticlesPerHour = 80;

    private readonly FxBurst[] _bursts = new FxBurst[MaxBursts];
    private SpriteSet _bolt = null!;
    private SpriteSet _beam = null!;
    private SpriteSet _halo = null!;
    private Color _inspire;
    private Color _flash;

    /// <summary>Bursts still running.</summary>
    public int Active { get; private set; }

    public void Bind(SpriteCatalog catalog)
    {
        _bolt = catalog.Get(SpriteKeys.Bolt);
        _beam = catalog.Get(SpriteKeys.Beam);
        _halo = catalog.Get(SpriteKeys.Glow);
        _inspire = catalog.Tint(SpriteKeys.InspireTint);
        _flash = catalog.Tint(SpriteKeys.FlashTint);
    }

    public void Clear()
    {
        Array.Clear(_bursts);
        Active = 0;
    }

    /// <summary>Lightning on <paramref name="target"/> (the smitten villager's feet): bolt, flash, dust and sparks.</summary>
    public void Smite(Vector2 target)
    {
        Add(FxBurstKind.Smite, target, 0, SmiteHours);
        Scuffle(target);
        var t = kit.Map.TileSize;
        for (var i = 0; i < 6; i++)
        {
            kit.Pool.Spawn(target, new Vector2(kit.Rand(-0.8f, 0.8f), kit.Rand(-1.6f, -0.8f)) * t, kit.Rand(1.2f, 2f), FxLook.Ember);
        }
    }

    /// <summary>A puff of dust: two people came to blows.</summary>
    public void Scuffle(Vector2 at)
    {
        var t = kit.Map.TileSize;
        for (var i = 0; i < 8; i++)
        {
            var side = i % 2 == 0 ? -1 : 1;
            kit.Pool.Spawn(at + new Vector2(side * kit.Rand(0, 0.3f) * t, kit.Rand(-0.1f, 0.1f) * t),
                new Vector2(side * kit.Rand(0.4f, 1.2f) * t, kit.Rand(-0.35f, -0.05f) * t), kit.Rand(3.5f, 5.5f), FxLook.Dust);
        }
    }

    /// <summary>A small burst of golden sparkles over someone.</summary>
    public void Sparkle(Vector2 at)
    {
        var t = kit.Map.TileSize;
        for (var i = 0; i < 9; i++)
        {
            kit.Pool.Spawn(at + new Vector2(kit.Rand(-0.6f, 0.6f), kit.Rand(-1.5f, -0.9f)) * t, new Vector2(kit.Rand(-0.1f, 0.1f), 0.2f) * t, kit.Rand(2.5f, 5f), FxLook.Sparkle);
        }
    }

    /// <summary>A short burst over the whole town: motes rise when a law is decreed, sparkles fall when one is lifted.</summary>
    public void Decree(Vector2 centre, float radius, bool enabled) => Add(enabled ? FxBurstKind.Decreed : FxBurstKind.Repealed, centre, radius, DecreeHours);

    public void Bless(Vector2 centre, float radius) => Add(FxBurstKind.Bless, centre, radius, BlessHours);

    public void Inspire(Vector2 centre, float radius) => Add(FxBurstKind.Inspire, centre, radius, InspireHours);

    /// <summary>Ends bursts whose time is up and lets the running Bless and Inspire bursts spawn their particles.</summary>
    public void Emit(float dt)
    {
        var now = kit.Clock!.Now;
        var t = kit.Map.TileSize;
        var active = 0;
        for (var i = 0; i < _bursts.Length; i++)
        {
            ref var b = ref _bursts[i];
            if (b.Kind == FxBurstKind.None)
            {
                continue;
            }

            if (now - b.Start >= b.Hours)
            {
                b.Kind = FxBurstKind.None;
                continue;
            }

            active++;
            if (b.Kind is FxBurstKind.Bless or FxBurstKind.Repealed)
            {
                for (var n = kit.Count(b.Kind == FxBurstKind.Bless ? 9 : DecreeParticlesPerHour, dt); n > 0; n--)
                {
                    kit.Pool.Spawn(InArea(b) - new Vector2(0, 1.3f * t), new Vector2(kit.Rand(-0.05f, 0.05f), 0.45f) * t, kit.Rand(2.5f, 3.5f), FxLook.Sparkle);
                }
            }
            else if (b.Kind is FxBurstKind.Inspire or FxBurstKind.Decreed)
            {
                for (var n = kit.Count(b.Kind == FxBurstKind.Inspire ? 7 : DecreeParticlesPerHour, dt); n > 0; n--)
                {
                    kit.Pool.Spawn(InArea(b), new Vector2(0, -0.7f) * t, kit.Rand(2.5f, 3.5f), b.Kind == FxBurstKind.Inspire ? FxLook.Mote : FxLook.Sparkle);
                }
            }
        }

        Active = active;
    }

    /// <summary>The bolt and flash of a Smite, the beam and halo of an Inspire (Bless is all particles).</summary>
    public void Paint(CanvasItem canvas, double now)
    {
        foreach (ref readonly var b in _bursts.AsSpan())
        {
            if (b.Kind != FxBurstKind.None)
            {
                Paint(canvas, b, (float)(now - b.Start));
            }
        }
    }

    private void Paint(CanvasItem canvas, in FxBurst b, float age)
    {
        var scale = kit.Map.ArtScale;
        switch (b.Kind)
        {
            case FxBurstKind.Smite:
                if (age < FlashHours)
                {
                    kit.DrawCentred(canvas, _halo, b.At + new Vector2(0, -kit.Map.TileSize * 0.4f), 5, _flash with { A = 0.9f * (1 - (age / FlashHours)) });
                }

                // The bolt flickers: on, off, on, on … then gone.
                if (age < BoltHours && (int)(age / 0.4f) % 3 != 1)
                {
                    _bolt.Draw(canvas, b.At - new Vector2(_bolt.Size.X / 2, _bolt.Size.Y) * scale, scale, Colors.White);
                }

                break;
            case FxBurstKind.Decreed or FxBurstKind.Repealed:
                // A light that spreads over the town when a law is given, and draws back when it is taken away.
                var part = Mathf.Clamp(age / b.Hours, 0, 1);
                var spread = b.Kind == FxBurstKind.Decreed ? part : 1 - part;
                kit.DrawCentred(canvas, _halo, b.At, Mathf.Lerp(2, DecreeHaloScale, spread), _flash with { A = 0.55f * (1 - part) });
                break;
            case FxBurstKind.Inspire:
                var a = Mathf.Sin(Mathf.Pi * Mathf.Clamp(age / b.Hours, 0, 1));
                var piece = _beam.Pieces[0];
                var width = _beam.Size.X * scale * 1.5f;
                var tile = _beam.Size.Y * scale;
                for (var k = 1; k <= 6; k++)
                {
                    var rect = new Rect2(b.At.X - (width / 2), b.At.Y - (k * tile), width, tile);
                    canvas.DrawTextureRectRegion(piece.Texture, rect, piece.Region, _inspire with { A = a * Mathf.Min(1, 1.2f - (k * 0.12f)) });
                }

                kit.DrawCentred(canvas, _halo, b.At, 3, _inspire with { A = a * 0.6f });
                break;
        }
    }

    private void Add(FxBurstKind kind, Vector2 at, float radius, float hours)
    {
        var now = kit.Clock?.Now ?? 0;
        var slot = 0;
        for (var i = 0; i < _bursts.Length; i++)
        {
            if (_bursts[i].Kind == FxBurstKind.None)
            {
                slot = i;
                break;
            }

            if (_bursts[i].Start < _bursts[slot].Start)
            {
                slot = i; // all busy: the oldest gives way
            }
        }

        _bursts[slot] = new FxBurst { Kind = kind, At = at, Radius = radius, Start = now, Hours = hours };
        Active = Math.Min(MaxBursts, Active + 1);
    }

    /// <summary>A random point in the burst's area (flattened like the ground).</summary>
    private Vector2 InArea(in FxBurst b)
    {
        var angle = kit.Rand(0, Mathf.Tau);
        var r = Mathf.Sqrt(kit.Rand(0, 1)) * b.Radius;
        return b.At + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * r;
    }
}
