using Godot;

namespace StopPlayingGod;

/// <summary>
/// Riot torches (D93): every other rioter who is drawn (id order, so it is stable) holds a two-frame torch with a glow
/// and rising embers, at most <see cref="MaxTorches"/>. Who riots and for how long is Core's (<c>RiotBroke</c>).
/// </summary>
public sealed class TorchEffects(FxKit kit)
{
    public const int MaxTorches = 6;

    private readonly Walker[] _torches = new Walker[MaxTorches];
    private VillagersLayer? _villagers;
    private SpriteSet[] _torch = [];
    private SpriteSet _halo = null!;
    private Color _fireGlow;

    /// <summary>Torches drawn over rioters this frame.</summary>
    public int Count { get; private set; }

    public void Bind(SpriteCatalog catalog, VillagersLayer villagers)
    {
        _villagers = villagers;
        _torch = catalog.Family(SpriteKeys.Torch).ToArray();
        _halo = catalog.Get(SpriteKeys.Glow);
        _fireGlow = catalog.Tint(SpriteKeys.FireGlowTint);
    }

    public void Clear() => Count = 0;

    /// <summary>Picks this frame's torch bearers and lets each torch throw embers.</summary>
    public void Emit(float dt)
    {
        Find();
        for (var i = 0; i < Count; i++)
        {
            for (var n = kit.Count(1.5f, dt); n > 0; n--)
            {
                kit.Pool.Spawn(Flame(_torches[i]), new Vector2(kit.Rand(-0.15f, 0.15f), kit.Rand(-0.9f, -0.5f)) * kit.Map.TileSize, kit.Rand(0.8f, 1.5f), FxLook.Ember);
            }
        }
    }

    public void Paint(CanvasItem canvas, double now, float haloAlpha)
    {
        var t = kit.Map.TileSize;
        for (var i = 0; i < Count; i++)
        {
            var w = _torches[i];
            var frame = _torch[(int)((now * 3) + w.Id) % _torch.Length];
            var hand = Hand(w);
            kit.DrawCentred(canvas, _halo, hand + new Vector2(0, -0.35f * t), 2, _fireGlow with { A = haloAlpha * 0.6f });
            kit.DrawCentred(canvas, frame, hand + new Vector2(0, -0.25f * t), 1, Colors.White);
        }
    }

    private void Find()
    {
        Count = 0;
        if (_villagers is null)
        {
            return;
        }

        var rioter = 0;
        var all = _villagers.All;
        for (var i = 0; i < all.Count && Count < MaxTorches; i++)
        {
            var w = all[i];
            if (w.Riot > 0 && _villagers.IsDrawn(w) && rioter++ % 2 == 0)
            {
                _torches[Count++] = w;
            }
        }
    }

    /// <summary>The torch is held up on the side the villager faces.</summary>
    private Vector2 Hand(Walker w) => w.Position + (new Vector2(5 * w.Facing, -6) * kit.Map.ArtScale);

    private Vector2 Flame(Walker w) => Hand(w) + new Vector2(0, -12 * kit.Map.ArtScale);
}
