using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Fire on burning houses (D93): flames and smoke while <see cref="BuildingsLayer"/> shows a plot burning, one big puff
/// when it burns down, then smoulder smoke – and every particle of a plot dies the moment it is built on again, so
/// nothing lingers over a rebuilt house at 4×. The flames' warm halo is drawn above the night tint. What burns is
/// Core's (<c>HouseBurned</c>); this only shows it.
/// </summary>
public sealed class FireEffects(FxKit kit)
{
    /// <summary>Game hours a burned-down house keeps smoking as a ruin.</summary>
    public const float SmoulderHours = 16;

    /// <summary>The longest a particle lives (the burn-down puff), in game hours.</summary>
    public const float LongestParticleHours = 6;

    private readonly HashSet<TilePos> _firePlots = new();
    private readonly HashSet<TilePos> _seen = new();
    private readonly List<TilePos> _ended = new();
    private BuildingsLayer? _buildings;
    private SpriteSet _halo = null!;
    private Color _fireGlow;

    /// <summary>True while any plot is burning or smoking.</summary>
    public bool Any => _firePlots.Count > 0;

    public void Bind(SpriteCatalog catalog, BuildingsLayer buildings)
    {
        _buildings = buildings;
        _halo = catalog.Get(SpriteKeys.Glow);
        _fireGlow = catalog.Tint(SpriteKeys.FireGlowTint);
    }

    public void Clear() => _firePlots.Clear();

    /// <summary>Live fire and smoke particles of the house on <paramref name="plot"/>.</summary>
    public int ParticlesOf(TilePos plot) => kit.Pool.CountOwnedBy(Key(plot));

    /// <summary>Burning houses flame and smoke; a burned-down house puffs once and smoulders; a rebuilt plot's smoke ends at once.</summary>
    public void Emit(float dt)
    {
        _seen.Clear();
        var pool = kit.Pool;
        if (_buildings is not null && kit.Clock is { } clock)
        {
            var t = kit.Map.TileSize;
            var ruins = _buildings.Ruins;
            for (var i = 0; i < ruins.Count; i++)
            {
                var (plot, tick) = ruins[i];
                _seen.Add(plot);
                var age = (float)Math.Max(0, clock.Now - tick);
                var centre = kit.Map.HouseCentre(plot);
                var owner = Key(plot);
                if (age < BuildingsLayer.BurningHours)
                {
                    for (var n = kit.Count(10, dt); n > 0; n--)
                    {
                        pool.Spawn(centre + new Vector2(kit.Rand(-0.7f, 0.7f) * t, kit.Rand(-0.9f, 0.6f) * t), new Vector2(kit.Rand(-0.1f, 0.1f), -0.5f) * t, kit.Rand(0.9f, 1.4f), FxLook.Flame, owner);
                    }

                    for (var n = kit.Count(3, dt); n > 0; n--)
                    {
                        pool.Spawn(centre + new Vector2(kit.Rand(-0.5f, 0.5f) * t, -0.9f * t), new Vector2(0.12f, -0.55f) * t, kit.Rand(3, 4), FxLook.SmokeSmall, owner);
                    }

                    continue;
                }

                if (age - dt < BuildingsLayer.BurningHours)
                {
                    for (var n = 0; n < 10; n++)
                    {
                        pool.Spawn(centre + new Vector2(kit.Rand(-0.8f, 0.8f) * t, kit.Rand(-0.4f, 0.6f) * t), new Vector2(kit.Rand(-0.3f, 0.3f), kit.Rand(-0.6f, -0.3f)) * t, kit.Rand(4, LongestParticleHours), FxLook.SmokeBig, owner);
                    }
                }

                if (age < BuildingsLayer.BurningHours + SmoulderHours)
                {
                    for (var n = kit.Count(1.2f, dt); n > 0; n--)
                    {
                        pool.Spawn(centre + new Vector2(kit.Rand(-0.4f, 0.4f) * t, -0.2f * t), new Vector2(0.1f, -0.45f) * t, kit.Rand(2.5f, 4), FxLook.SmokeSmall, owner);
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
            pool.Kill(Key(plot));
        }

        foreach (var plot in _seen)
        {
            _firePlots.Add(plot);
        }
    }

    /// <summary>The flickering warm glow over every house that is still burning.</summary>
    public void PaintHalos(CanvasItem canvas, double now, float haloAlpha)
    {
        if (_buildings is null)
        {
            return;
        }

        var ruins = _buildings.Ruins;
        for (var i = 0; i < ruins.Count; i++)
        {
            var (plot, tick) = ruins[i];
            if (now - tick < BuildingsLayer.BurningHours)
            {
                var flicker = 0.85f + (0.15f * Mathf.Sin((float)now * 9 + plot.X));
                kit.DrawCentred(canvas, _halo, kit.Map.HouseCentre(plot), 4, _fireGlow with { A = haloAlpha * flicker });
            }
        }
    }

    private static int Key(TilePos plot) => (plot.X * 4096) + plot.Y;
}
