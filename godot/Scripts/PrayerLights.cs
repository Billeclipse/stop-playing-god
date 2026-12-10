using Godot;

namespace StopPlayingGod;

/// <summary>
/// The light over whoever has an open prayer, so the petitioner on a prayer card can be found in the town. Restyled in
/// the pixel art (D93): the Emotes Pack "?" balloon over a stepped, pulsing glow, both drawn at a whole number of screen
/// pixels per art pixel so they stay crisp. This is the prayer's "?" emote – kept out of <see cref="EmoteLayer"/>'s
/// budget because a card points at this person and their light must never be dropped. Drawn in screen space above the
/// map instead of in the world: it keeps a readable size however far the camera has pulled back and it is not dimmed by
/// the night tint. <see cref="Main"/> tells it every frame where the praying villagers are on screen; it decides nothing.
/// </summary>
public sealed partial class PrayerLights : Node2D
{
    /// <summary>The lamp's radius on screen never goes below this, in pixels.</summary>
    public const float MinRadiusPixels = 8;

    private readonly List<Vector2> _heads = new();
    private Rect2 _mapRect;
    private float _radius = MinRadiusPixels;
    private double _time;
    private bool _drawn;
    private SpriteSet? _balloon;
    private SpriteSet? _glow;
    private Color _glowColour = Palette.Ambiguous;

    public PrayerLights() => TextureFilter = TextureFilterEnum.Nearest;

    /// <summary>Lamp radius in screen pixels at this zoom: in proportion to a villager when close, never below the minimum.</summary>
    public static float Radius(float tileSize, float zoom) => Mathf.Max(MinRadiusPixels, tileSize * 0.11f * zoom);

    /// <summary>How many lights were placed this frame (the smoke test reads it).</summary>
    public int Count => _heads.Count;

    /// <summary>Screen position of the lamp (the balloon's centre) of light <paramref name="index"/>.</summary>
    public Vector2 LampAt(int index) => Lamp(_heads[index]);

    /// <summary>The radius the lamps are drawn with this frame, in screen pixels.</summary>
    public float CurrentRadius => _radius;

    /// <summary>Screen pixels per art pixel of the balloon (a whole number, from the radius).</summary>
    public float PixelSize => Mathf.Max(1, Mathf.Floor(_radius / 4));

    /// <summary>The "?" balloon and the glow come from the catalog.</summary>
    public void Bind(SpriteCatalog catalog)
    {
        _balloon = catalog.Get(SpriteKeys.EmoteQuestion);
        _glow = catalog.Get(SpriteKeys.Glow);
    }

    /// <summary>Starts this frame's list: lights are only drawn inside <paramref name="mapRect"/> (never over the HUD).</summary>
    public void Begin(Rect2 mapRect, float radius)
    {
        _heads.Clear();
        _mapRect = mapRect;
        _radius = radius;
    }

    /// <summary>A praying villager's head, in screen coordinates.</summary>
    public void Add(Vector2 headOnScreen) => _heads.Add(headOnScreen);

    public override void _Process(double delta)
    {
        // Real time, not game time: the light is how the god finds the petitioner, so it keeps pulsing while paused.
        _time += delta;
        if (_heads.Count > 0 || _drawn)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        _drawn = false;
        if (_balloon is null || _glow is null)
        {
            return;
        }

        var pixel = PixelSize;
        var pulse = (int)(_time * 2.5) % 3; // three hard steps, like the glow itself
        var bob = (int)(_time * 2) % 2;
        foreach (var head in _heads)
        {
            var lamp = Lamp(head);
            if (!_mapRect.Grow(-_radius).HasPoint(lamp))
            {
                continue;
            }

            _drawn = true;
            var glowSize = _glow.Size * pixel * (2.5f + (0.5f * pulse));
            DrawTextureRectRegion(_glow.Pieces[0].Texture, new Rect2((lamp - (glowSize / 2)).Round(), glowSize), _glow.Pieces[0].Region, _glowColour with { A = 0.9f });
            var size = _balloon.Size * pixel;
            _balloon.Draw(this, (lamp - (size / 2) - new Vector2(0, bob * pixel)).Round(), pixel, Colors.White);
        }
    }

    /// <summary>The balloon (16 art pixels tall) sits just above the head.</summary>
    private Vector2 Lamp(Vector2 head) => head + new Vector2(0, -((8 * PixelSize) + 2));
}
