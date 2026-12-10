using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// World effects in the Tiny family's pixel style (D93): fire and smoke on burning houses and a smoke puff when one
/// burns down, lightning + flash + dust for Smite, golden sparkles falling for Bless, a column of light and rising motes
/// for Inspire, torches and sparks over rioters. Everything lives in GAME HOURS from <see cref="GameClock"/>: effects
/// freeze while paused, run faster at 4×, and a fire lasts exactly as long as <see cref="BuildingsLayer"/> shows the
/// house burning (then smoulders a while), so nothing lingers over a rebuilt house. Particles come from one fixed pool
/// and bursts from a fixed array – nothing is allocated while effects play. Smoke and dust draw here, in the world, so
/// the night darkens them; anything that gives light draws through <see cref="FxGlow"/> above the night tint.
/// Presentation only: what burns and who riots is Core's.
/// </summary>
public sealed partial class FxLayer : Node2D
{
    public const int PoolSize = 1024;

    /// <summary>Game hours a burned-down house keeps smoking as a ruin.</summary>
    public const float SmoulderHours = 16;

    /// <summary>The longest a particle lives (the burn-down puff), in game hours.</summary>
    public const float LongestParticleHours = 6;

    private const int MaxBursts = 16;
    private const int MaxTorches = 6;
    private const int MaxPerEmitterPerFrame = 16;
    private const float SmiteHours = 6;
    private const float BoltHours = 2.4f;
    private const float FlashHours = 1.5f;
    private const float BlessHours = 10;
    private const float InspireHours = 10;

    private readonly FxPool _pool = new(PoolSize);
    private readonly FxBurst[] _bursts = new FxBurst[MaxBursts];
    private readonly Walker[] _torches = new Walker[MaxTorches];
    private readonly HashSet<TilePos> _firePlots = new();
    private readonly HashSet<TilePos> _seen = new();
    private readonly List<TilePos> _ended = new();
    private readonly Spg.Core.Randomness.SeededRandom _rng = new(12345);
    private TileMapping _map = new(32);
    private GameClock? _clock;
    private BuildingsLayer? _buildings;
    private VillagersLayer? _villagers;
    private FxGlow? _glow;
    private SpriteSet[] _flame = [];
    private SpriteSet[] _smoke = [];
    private SpriteSet[] _sparkle = [];
    private SpriteSet[] _torch = [];
    private SpriteSet _dust = null!;
    private SpriteSet _bolt = null!;
    private SpriteSet _beam = null!;
    private SpriteSet _ember = null!;
    private SpriteSet _halo = null!;
    private Color _inspire;
    private Color _fireGlow;
    private Color _flash;
    private int _torchCount;
    private bool _drew;

    /// <summary>How dark it is (0 day … 1 night), from <see cref="DayNight"/>: glows are stronger at night.</summary>
    public float Night { get; set; }

    /// <summary>Game hours after a house burned down until no fire or smoke of it can remain.</summary>
    public static float FireTraceHours => BuildingsLayer.BurningHours + SmoulderHours + LongestParticleHours;

    public int ActiveParticles => _pool.Active;

    public int PeakParticles => _pool.Peak;

    public int Capacity => _pool.Capacity;

    /// <summary>Bursts (smite, bless, inspire) still running.</summary>
    public int ActiveBursts { get; private set; }

    /// <summary>Torches drawn over rioters this frame.</summary>
    public int Torches => _torchCount;

    /// <summary>Live fire and smoke particles of the house on <paramref name="plot"/>.</summary>
    public int ParticlesOf(TilePos plot) => _pool.CountOwnedBy(Key(plot));

    /// <summary>A number that changes whenever any effect moves, ages or appears (the SmokeTest's freeze check).</summary>
    public double Fingerprint
    {
        get
        {
            double sum = _pool.Active;
            foreach (var p in _pool.Items)
            {
                if (p.Life > 0)
                {
                    sum += p.Life + p.Position.X + (p.Position.Y * 0.5);
                }
            }

            return sum + (_clock?.Now ?? 0);
        }
    }

    public void Bind(SpriteCatalog catalog, TileMapping map, GameClock clock, BuildingsLayer buildings, VillagersLayer villagers, FxGlow glow)
    {
        _map = map;
        _clock = clock;
        _buildings = buildings;
        _villagers = villagers;
        _glow = glow;
        glow.Effects = this;
        _flame = catalog.Family(SpriteKeys.Flame).ToArray();
        _smoke = catalog.Family(SpriteKeys.Smoke).ToArray();
        _sparkle = catalog.Family(SpriteKeys.Sparkle).ToArray();
        _torch = catalog.Family(SpriteKeys.Torch).ToArray();
        _dust = catalog.Get(SpriteKeys.Dust);
        _bolt = catalog.Get(SpriteKeys.Bolt);
        _beam = catalog.Get(SpriteKeys.Beam);
        _ember = catalog.Get(SpriteKeys.Ember);
        _halo = catalog.Get(SpriteKeys.Glow);
        _inspire = catalog.Tint(SpriteKeys.InspireTint);
        _fireGlow = catalog.Tint(SpriteKeys.FireGlowTint);
        _flash = catalog.Tint(SpriteKeys.FlashTint);
        Clear();
    }

    /// <summary>A new world: every effect ends at once.</summary>
    public void Clear()
    {
        _pool.Clear();
        Array.Clear(_bursts);
        _firePlots.Clear();
        _torchCount = 0;
        ActiveBursts = 0;
        QueueRedraw();
        _glow?.QueueRedraw();
    }

    /// <summary>Lightning on <paramref name="target"/> (the smitten villager's feet): bolt, flash, dust and sparks.</summary>
    public void Smite(Vector2 target)
    {
        AddBurst(FxBurstKind.Smite, target, 0, SmiteHours);
        var t = _map.TileSize;
        for (var i = 0; i < 8; i++)
        {
            var side = i % 2 == 0 ? -1 : 1;
            _pool.Spawn(target + new Vector2(side * Rand(0, 0.3f) * t, Rand(-0.1f, 0.1f) * t),
                new Vector2(side * Rand(0.4f, 1.2f) * t, Rand(-0.35f, -0.05f) * t), Rand(3.5f, 5.5f), FxLook.Dust);
        }

        for (var i = 0; i < 6; i++)
        {
            _pool.Spawn(target, new Vector2(Rand(-0.8f, 0.8f), Rand(-1.6f, -0.8f)) * t, Rand(1.2f, 2f), FxLook.Ember);
        }
    }

    /// <summary>Golden sparkles falling over the blessed area for a while.</summary>
    public void Bless(Vector2 centre, float radius) => AddBurst(FxBurstKind.Bless, centre, radius, BlessHours);

    /// <summary>A column of light at the centre and motes rising over the inspired area.</summary>
    public void Inspire(Vector2 centre, float radius) => AddBurst(FxBurstKind.Inspire, centre, radius, InspireHours);

    public override void _Process(double delta)
    {
        if (_clock is null)
        {
            return;
        }

        var dt = _clock.Delta;
        _pool.Step(dt);
        EmitFires(dt);
        EmitBursts(dt);
        FindTorches();
        for (var i = 0; i < _torchCount; i++)
        {
            for (var n = Count(1.5f, dt); n > 0; n--)
            {
                _pool.Spawn(TorchFlame(_torches[i]), new Vector2(Rand(-0.15f, 0.15f), Rand(-0.9f, -0.5f)) * _map.TileSize, Rand(0.8f, 1.5f), FxLook.Ember);
            }
        }

        var any = _pool.Active > 0 || ActiveBursts > 0 || _firePlots.Count > 0 || _torchCount > 0;
        if (any || _drew)
        {
            QueueRedraw();
            _glow?.QueueRedraw();
        }

        _drew = any;
    }

    /// <summary>Smoke and dust: in the world, under the night tint and the lost-town look.</summary>
    public override void _Draw()
    {
        foreach (var p in _pool.Items)
        {
            if (p.Life <= 0)
            {
                continue;
            }

            var sprite = p.Look switch
            {
                FxLook.SmokeSmall => _smoke[0],
                FxLook.SmokeBig => _smoke[^1],
                FxLook.Dust => _dust,
                _ => null,
            };

            if (sprite is not null)
            {
                DrawCentred(this, sprite, p.Position, 1, new Color(1, 1, 1, Fade(p) * 0.85f));
            }
        }
    }

    /// <summary>Flames, sparks, sparkles, motes, bolts, beams, torches and glows: above the night tint (<see cref="FxGlow"/>).</summary>
    public void PaintGlow(CanvasItem canvas)
    {
        if (_clock is null)
        {
            return;
        }

        var now = _clock.Now;
        var t = _map.TileSize;
        var haloAlpha = 0.25f + (0.55f * Night);
        if (_buildings is not null)
        {
            var ruins = _buildings.Ruins;
            for (var i = 0; i < ruins.Count; i++)
            {
                var (plot, tick) = ruins[i];
                if (now - tick < BuildingsLayer.BurningHours)
                {
                    var flicker = 0.85f + (0.15f * Mathf.Sin((float)now * 9 + plot.X));
                    DrawCentred(canvas, _halo, _map.HouseCentre(plot), 4, _fireGlow with { A = haloAlpha * flicker });
                }
            }
        }

        for (var i = 0; i < _torchCount; i++)
        {
            var w = _torches[i];
            var frame = _torch[(int)((now * 3) + w.Id) % _torch.Length];
            var hand = TorchHand(w);
            DrawCentred(canvas, _halo, hand + new Vector2(0, -0.35f * t), 2, _fireGlow with { A = haloAlpha * 0.6f });
            DrawCentred(canvas, frame, hand + new Vector2(0, -0.25f * t), 1, Colors.White);
        }

        foreach (ref readonly var b in _bursts.AsSpan())
        {
            if (b.Kind != FxBurstKind.None)
            {
                PaintBurst(canvas, b, (float)(now - b.Start));
            }
        }

        foreach (var p in _pool.Items)
        {
            if (p.Life <= 0)
            {
                continue;
            }

            switch (p.Look)
            {
                case FxLook.Flame:
                    DrawCentred(canvas, _flame[(int)(p.Life * 5) % _flame.Length], p.Position, 1, new Color(1, 1, 1, Fade(p)));
                    break;
                case FxLook.Sparkle:
                    DrawCentred(canvas, _sparkle[(int)(p.Life * 4) % _sparkle.Length], p.Position, 1, new Color(1, 1, 1, Fade(p)));
                    break;
                case FxLook.Mote:
                    DrawCentred(canvas, _sparkle[^1], p.Position, 1, _inspire with { A = Fade(p) });
                    break;
                case FxLook.Ember:
                    DrawCentred(canvas, _ember, p.Position, 1, new Color(1, 1, 1, Fade(p)));
                    break;
            }
        }
    }

    private void PaintBurst(CanvasItem canvas, in FxBurst b, float age)
    {
        var scale = _map.ArtScale;
        switch (b.Kind)
        {
            case FxBurstKind.Smite:
                if (age < FlashHours)
                {
                    DrawCentred(canvas, _halo, b.At + new Vector2(0, -_map.TileSize * 0.4f), 5, _flash with { A = 0.9f * (1 - (age / FlashHours)) });
                }

                // The bolt flickers: on, off, on, on … then gone.
                if (age < BoltHours && (int)(age / 0.4f) % 3 != 1)
                {
                    _bolt.Draw(canvas, b.At - new Vector2(_bolt.Size.X / 2, _bolt.Size.Y) * scale, scale, Colors.White);
                }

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

                DrawCentred(canvas, _halo, b.At, 3, _inspire with { A = a * 0.6f });
                break;
        }
    }

    /// <summary>Burning houses flame and smoke; a burned-down house puffs once and smoulders; a rebuilt plot's smoke ends at once.</summary>
    private void EmitFires(float dt)
    {
        _seen.Clear();
        if (_buildings is not null && _clock is not null)
        {
            var t = _map.TileSize;
            var ruins = _buildings.Ruins;
            for (var i = 0; i < ruins.Count; i++)
            {
                var (plot, tick) = ruins[i];
                _seen.Add(plot);
                var age = (float)Math.Max(0, _clock.Now - tick);
                var centre = _map.HouseCentre(plot);
                var owner = Key(plot);
                if (age < BuildingsLayer.BurningHours)
                {
                    for (var n = Count(10, dt); n > 0; n--)
                    {
                        _pool.Spawn(centre + new Vector2(Rand(-0.7f, 0.7f) * t, Rand(-0.9f, 0.6f) * t), new Vector2(Rand(-0.1f, 0.1f), -0.5f) * t, Rand(0.9f, 1.4f), FxLook.Flame, owner);
                    }

                    for (var n = Count(3, dt); n > 0; n--)
                    {
                        _pool.Spawn(centre + new Vector2(Rand(-0.5f, 0.5f) * t, -0.9f * t), new Vector2(0.12f, -0.55f) * t, Rand(3, 4), FxLook.SmokeSmall, owner);
                    }

                    continue;
                }

                if (age - dt < BuildingsLayer.BurningHours)
                {
                    for (var n = 0; n < 10; n++)
                    {
                        _pool.Spawn(centre + new Vector2(Rand(-0.8f, 0.8f) * t, Rand(-0.4f, 0.6f) * t), new Vector2(Rand(-0.3f, 0.3f), Rand(-0.6f, -0.3f)) * t, Rand(4, LongestParticleHours), FxLook.SmokeBig, owner);
                    }
                }

                if (age < BuildingsLayer.BurningHours + SmoulderHours)
                {
                    for (var n = Count(1.2f, dt); n > 0; n--)
                    {
                        _pool.Spawn(centre + new Vector2(Rand(-0.4f, 0.4f) * t, -0.2f * t), new Vector2(0.1f, -0.45f) * t, Rand(2.5f, 4), FxLook.SmokeSmall, owner);
                    }
                }
            }
        }

        _ended.Clear();
        foreach (var plot in _firePlots)
        {
            if (!_seen.Contains(plot))
            {
                _ended.Add(plot);
            }
        }

        foreach (var plot in _ended)
        {
            _firePlots.Remove(plot);
            _pool.Kill(Key(plot));
        }

        foreach (var plot in _seen)
        {
            _firePlots.Add(plot);
        }
    }

    private void EmitBursts(float dt)
    {
        var now = _clock!.Now;
        var t = _map.TileSize;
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
            if (b.Kind == FxBurstKind.Bless)
            {
                for (var n = Count(9, dt); n > 0; n--)
                {
                    _pool.Spawn(InArea(b) - new Vector2(0, 1.3f * t), new Vector2(Rand(-0.05f, 0.05f), 0.45f) * t, Rand(2.5f, 3.5f), FxLook.Sparkle);
                }
            }
            else if (b.Kind == FxBurstKind.Inspire)
            {
                for (var n = Count(7, dt); n > 0; n--)
                {
                    _pool.Spawn(InArea(b), new Vector2(0, -0.7f) * t, Rand(2.5f, 3.5f), FxLook.Mote);
                }
            }
        }

        ActiveBursts = active;
    }

    /// <summary>Every other rioter who is drawn holds a torch, at most <see cref="MaxTorches"/> (id order, so it is stable).</summary>
    private void FindTorches()
    {
        _torchCount = 0;
        if (_villagers is null)
        {
            return;
        }

        var rioter = 0;
        var all = _villagers.All;
        for (var i = 0; i < all.Count && _torchCount < MaxTorches; i++)
        {
            var w = all[i];
            if (w.Riot > 0 && _villagers.IsDrawn(w) && rioter++ % 2 == 0)
            {
                _torches[_torchCount++] = w;
            }
        }
    }

    /// <summary>The torch is held up on the side the villager faces.</summary>
    private Vector2 TorchHand(Walker w) => w.Position + (new Vector2(5 * w.Facing, -6) * _map.ArtScale);

    private Vector2 TorchFlame(Walker w) => TorchHand(w) + new Vector2(0, -12 * _map.ArtScale);

    private void AddBurst(FxBurstKind kind, Vector2 at, float radius, float hours)
    {
        var now = _clock?.Now ?? 0;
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
        ActiveBursts = Math.Min(MaxBursts, ActiveBursts + 1);
        QueueRedraw();
        _glow?.QueueRedraw();
    }

    /// <summary>A sprite centred on <paramref name="at"/>, snapped to the art-pixel grid, at <paramref name="size"/> × art scale.</summary>
    private void DrawCentred(CanvasItem canvas, SpriteSet sprite, Vector2 at, float size, Color modulate)
    {
        var scale = _map.ArtScale;
        var snapped = (at / scale).Round() * scale;
        var piece = sprite.Pieces[0];
        var extent = sprite.Size * scale * size;
        canvas.DrawTextureRectRegion(piece.Texture, new Rect2(snapped - (extent / 2), extent), piece.Region, modulate);
    }

    /// <summary>A random point in the burst's area (flattened like the ground).</summary>
    private Vector2 InArea(in FxBurst b)
    {
        var angle = Rand(0, Mathf.Tau);
        var r = Mathf.Sqrt(Rand(0, 1)) * b.Radius;
        return b.At + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.6f) * r;
    }

    /// <summary>How many to spawn this frame for <paramref name="perHour"/> per game hour (random rounding, capped).</summary>
    private int Count(float perHour, float dt) => dt <= 0 ? 0 : Math.Min(MaxPerEmitterPerFrame, (int)((perHour * dt) + _rng.NextDouble()));

    private float Rand(float min, float max) => min + ((float)_rng.NextDouble() * (max - min));

    /// <summary>Fully drawn for the first two thirds of its life, then fading.</summary>
    private static float Fade(in FxParticle p) => Mathf.Clamp(p.Life / p.MaxLife * 3, 0, 1);

    private static int Key(TilePos plot) => (plot.X * 4096) + plot.Y;
}
