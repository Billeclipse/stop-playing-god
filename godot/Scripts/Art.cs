using Godot;

namespace StopPlayingGod;

/// <summary>
/// The procedural drawing that is left (D92): the law-breaker's "!" (until the emotes of G3) and the small triangle used
/// by HUD arrows and the selection marker, shared so the legend and the map match. The world and the people are pixel
/// art from <see cref="SpriteCatalog"/> now. Vertex buffers are reused, so drawing allocates nothing per frame.
/// </summary>
public static class Art
{
    private static readonly Vector2[] Tri = new Vector2[3];

    public static void Triangle(CanvasItem c, Vector2 a, Vector2 b, Vector2 d, Color colour)
    {
        Tri[0] = a;
        Tri[1] = b;
        Tri[2] = d;
        c.DrawColoredPolygon(Tri, colour);
    }

    /// <summary>Red "!" bubble above someone who just broke a law.</summary>
    public static void LawBrokenIcon(CanvasItem c, Vector2 feet, float size, float alpha)
    {
        var s = size / 32f;
        var centre = feet + new Vector2(0, -27 * s);
        c.DrawCircle(centre, 4.2f * s, new Color(0.85f, 0.12f, 0.1f, alpha));
        c.DrawCircle(centre, 4.2f * s, new Color(1, 1, 1, alpha * 0.9f), false, 1);
        c.DrawLine(centre + new Vector2(0, -2.6f * s), centre + new Vector2(0, 0.8f * s), new Color(1, 1, 1, alpha), 1.4f * s);
        c.DrawCircle(centre + new Vector2(0, 2.2f * s), 0.75f * s, new Color(1, 1, 1, alpha));
    }
}
