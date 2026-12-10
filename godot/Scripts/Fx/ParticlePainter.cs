using Godot;

namespace StopPlayingGod;

/// <summary>
/// Draws the particle pool (D93): smoke and dust in the world, under the night tint; flames, sparkles, motes and
/// embers above it, through <see cref="FxGlow"/>. Every look is a generated 16 px tile from the catalog.
/// </summary>
public sealed class ParticlePainter(FxKit kit)
{
    private SpriteSet[] _flame = [];
    private SpriteSet[] _smoke = [];
    private SpriteSet[] _sparkle = [];
    private SpriteSet _dust = null!;
    private SpriteSet _ember = null!;
    private Color _inspire;

    public void Bind(SpriteCatalog catalog)
    {
        _flame = catalog.Family(SpriteKeys.Flame).ToArray();
        _smoke = catalog.Family(SpriteKeys.Smoke).ToArray();
        _sparkle = catalog.Family(SpriteKeys.Sparkle).ToArray();
        _dust = catalog.Get(SpriteKeys.Dust);
        _ember = catalog.Get(SpriteKeys.Ember);
        _inspire = catalog.Tint(SpriteKeys.InspireTint);
    }

    /// <summary>Smoke and dust.</summary>
    public void PaintWorld(CanvasItem canvas)
    {
        foreach (var p in kit.Pool.Items)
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
                kit.DrawCentred(canvas, sprite, p.Position, 1, new Color(1, 1, 1, FxKit.Fade(p) * 0.85f));
            }
        }
    }

    /// <summary>Flames, sparkles, motes and embers.</summary>
    public void PaintGlow(CanvasItem canvas)
    {
        foreach (var p in kit.Pool.Items)
        {
            if (p.Life <= 0)
            {
                continue;
            }

            switch (p.Look)
            {
                case FxLook.Flame:
                    kit.DrawCentred(canvas, _flame[(int)(p.Life * 5) % _flame.Length], p.Position, 1, new Color(1, 1, 1, FxKit.Fade(p)));
                    break;
                case FxLook.Sparkle:
                    kit.DrawCentred(canvas, _sparkle[(int)(p.Life * 4) % _sparkle.Length], p.Position, 1, new Color(1, 1, 1, FxKit.Fade(p)));
                    break;
                case FxLook.Mote:
                    kit.DrawCentred(canvas, _sparkle[^1], p.Position, 1, _inspire with { A = FxKit.Fade(p) });
                    break;
                case FxLook.Ember:
                    kit.DrawCentred(canvas, _ember, p.Position, 1, new Color(1, 1, 1, FxKit.Fade(p)));
                    break;
            }
        }
    }
}
