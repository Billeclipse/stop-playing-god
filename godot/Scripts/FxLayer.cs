using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// World effects in the Tiny family's pixel style (D93): fire and smoke on burning houses, lightning for Smite,
/// sparkles for Bless, a column of light for Inspire, torches over rioters. A thin layer since D94: it owns one
/// <see cref="FxKit"/> (pool, random stream, clock) and runs the effect families – <see cref="FireEffects"/>,
/// <see cref="BurstEffects"/>, <see cref="TorchEffects"/> – in a fixed order, then paints the pool with
/// <see cref="ParticlePainter"/>. Everything lives in GAME HOURS: effects freeze while paused and run faster at 4×.
/// Smoke and dust draw here, under the night tint; anything that gives light draws through <see cref="FxGlow"/>.
/// Presentation only: what burns and who riots is Core's.
/// </summary>
public sealed partial class FxLayer : Node2D
{
    public const int PoolSize = 1024;

    /// <summary>How far from the plaza a decree's burst reaches.</summary>
    private const float DecreeTiles = 9;

    /// <summary>Game hours a burned-down house keeps smoking as a ruin.</summary>
    public const float SmoulderHours = FireEffects.SmoulderHours;

    /// <summary>The longest a particle lives (the burn-down puff), in game hours.</summary>
    public const float LongestParticleHours = FireEffects.LongestParticleHours;

    private readonly FxKit _kit = new(PoolSize);
    private readonly FireEffects _fires;
    private readonly BurstEffects _bursts;
    private readonly TorchEffects _torches;
    private readonly ParticlePainter _particles;
    private FxGlow? _glow;
    private bool _drew;

    public FxLayer()
    {
        _fires = new FireEffects(_kit);
        _bursts = new BurstEffects(_kit);
        _torches = new TorchEffects(_kit);
        _particles = new ParticlePainter(_kit);
    }

    /// <summary>How dark it is (0 day … 1 night), from <see cref="DayNight"/>: glows are stronger at night.</summary>
    public float Night { get; set; }

    /// <summary>Game hours after a house burned down until no fire or smoke of it can remain.</summary>
    public static float FireTraceHours => BuildingsLayer.BurningHours + SmoulderHours + LongestParticleHours;

    public int ActiveParticles => _kit.Pool.Active;

    public int PeakParticles => _kit.Pool.Peak;

    public int Capacity => _kit.Pool.Capacity;

    /// <summary>Bursts (smite, bless, inspire) still running.</summary>
    public int ActiveBursts => _bursts.Active;

    /// <summary>Torches drawn over rioters this frame.</summary>
    public int Torches => _torches.Count;

    /// <summary>Live fire and smoke particles of the house on <paramref name="plot"/>.</summary>
    public int ParticlesOf(TilePos plot) => _fires.ParticlesOf(plot);

    /// <summary>A number that changes whenever any effect moves, ages or appears (the SmokeTest's freeze check).</summary>
    public double Fingerprint
    {
        get
        {
            double sum = _kit.Pool.Active;
            foreach (var p in _kit.Pool.Items)
            {
                if (p.Life > 0)
                {
                    sum += p.Life + p.Position.X + (p.Position.Y * 0.5);
                }
            }

            return sum + (_kit.Clock?.Now ?? 0);
        }
    }

    public void Bind(SpriteCatalog catalog, TileMapping map, GameClock clock, BuildingsLayer buildings, VillagersLayer villagers, FxGlow glow)
    {
        _kit.Map = map;
        _kit.Clock = clock;
        _glow = glow;
        glow.Effects = this;
        _fires.Bind(catalog, buildings);
        _bursts.Bind(catalog);
        _torches.Bind(catalog, villagers);
        _particles.Bind(catalog);
        Clear();
    }

    /// <summary>A new world: every effect ends at once.</summary>
    public void Clear()
    {
        _kit.Pool.Clear();
        _bursts.Clear();
        _fires.Clear();
        _torches.Clear();
        Redraw();
    }

    /// <summary>Lightning on <paramref name="target"/> (the smitten villager's feet): bolt, flash, dust and sparks.</summary>
    public void Smite(Vector2 target)
    {
        _bursts.Smite(target);
        Redraw();
    }

    /// <summary>A puff of dust was raised here (the SmokeTest checks who stands beside it).</summary>
    public event Action<Vector2>? Scuffled;

    /// <summary>A puff of dust where two people fight.</summary>
    public void Scuffle(Vector2 at)
    {
        Scuffled?.Invoke(at);
        _bursts.Scuffle(at);
        Redraw();
    }

    /// <summary>A small burst of sparkles over someone who was just answered.</summary>
    public void Sparkle(Vector2 at)
    {
        _bursts.Sparkle(at);
        Redraw();
    }

    /// <summary>A short burst over the town: a law was decreed or lifted.</summary>
    public void Decree(Vector2 centre, bool enabled)
    {
        _bursts.Decree(centre, DecreeTiles * _kit.Map.TileSize, enabled);
        Redraw();
    }

    /// <summary>Golden sparkles falling over the blessed area for a while.</summary>
    public void Bless(Vector2 centre, float radius)
    {
        _bursts.Bless(centre, radius);
        Redraw();
    }

    /// <summary>A column of light at the centre and motes rising over the inspired area.</summary>
    public void Inspire(Vector2 centre, float radius)
    {
        _bursts.Inspire(centre, radius);
        Redraw();
    }

    public override void _Process(double delta)
    {
        if (_kit.Clock is not { } clock)
        {
            return;
        }

        // The order matters: the families share one random stream.
        var dt = clock.Delta;
        _kit.Pool.Step(dt);
        _fires.Emit(dt);
        _bursts.Emit(dt);
        _torches.Emit(dt);

        var any = _kit.Pool.Active > 0 || _bursts.Active > 0 || _fires.Any || _torches.Count > 0;
        if (any || _drew)
        {
            Redraw();
        }

        _drew = any;
    }

    /// <summary>Smoke and dust: in the world, under the night tint and the lost-town look.</summary>
    public override void _Draw() => _particles.PaintWorld(this);

    /// <summary>Flames, sparks, sparkles, motes, bolts, beams, torches and glows: above the night tint (<see cref="FxGlow"/>).</summary>
    public void PaintGlow(CanvasItem canvas)
    {
        if (_kit.Clock is not { } clock)
        {
            return;
        }

        var now = clock.Now;
        var haloAlpha = 0.25f + (0.55f * Night);
        _fires.PaintHalos(canvas, now, haloAlpha);
        _torches.Paint(canvas, now, haloAlpha);
        _bursts.Paint(canvas, now);
        _particles.PaintGlow(canvas);
    }

    private void Redraw()
    {
        QueueRedraw();
        _glow?.QueueRedraw();
    }
}
