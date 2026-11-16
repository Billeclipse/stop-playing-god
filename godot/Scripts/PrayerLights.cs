using Godot;

namespace StopPlayingGod;

/// <summary>
/// The light over whoever has an open prayer, so the petitioner on a prayer card can be found in the town. Drawn in
/// screen space above the map instead of in the world: it keeps a readable size however far the camera has pulled
/// back (in world units it shrank to a couple of pixels over a town of 200) and it is not dimmed by the night tint.
/// <see cref="Main"/> tells it every frame where the praying villagers are on screen; it decides nothing.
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

    /// <summary>Lamp radius in screen pixels at this zoom: in proportion to a villager when close, never below the minimum.</summary>
    public static float Radius(float tileSize, float zoom) => Mathf.Max(MinRadiusPixels, tileSize * 0.11f * zoom);

    /// <summary>How many lights were placed this frame (the smoke test reads it).</summary>
    public int Count => _heads.Count;

    /// <summary>Screen position of the lamp of light <paramref name="index"/>.</summary>
    public Vector2 LampAt(int index) => Lamp(_heads[index]);

    /// <summary>The radius the lamps are drawn with this frame, in screen pixels.</summary>
    public float CurrentRadius => _radius;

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
        // Real time, not game time: the ring keeps pulsing while the god has paused to look for them.
        _time += delta;
        if (_heads.Count > 0 || _drawn)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        _drawn = false;
        var pulse = 0.5f + (0.5f * Mathf.Sin((float)_time * 4f));
        foreach (var head in _heads)
        {
            var lamp = Lamp(head);
            if (!_mapRect.Grow(-_radius).HasPoint(lamp))
            {
                continue;
            }

            _drawn = true;
            DrawLine(head, lamp, Palette.HouseOutline, 4);
            DrawLine(head, lamp, Palette.Ambiguous, 2);
            DrawArc(lamp, _radius * (1.5f + (0.6f * pulse)), 0, Mathf.Tau, 32, new Color(Palette.Ambiguous, 0.8f - (0.55f * pulse)), 2);
            DrawCircle(lamp, _radius + 2, Palette.HouseOutline);
            DrawCircle(lamp, _radius, Palette.Ambiguous);
        }
    }

    /// <summary>The lamp sits on a short stalk above the head.</summary>
    private Vector2 Lamp(Vector2 head) => head + new Vector2(0, -_radius * 1.8f);
}
