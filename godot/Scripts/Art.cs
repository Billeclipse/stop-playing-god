using Godot;

namespace StopPlayingGod;

/// <summary>
/// The procedural drawing that is left (D93): the small triangle of the HUD's fold-out arrows (legend, board), which
/// G4's pixel UI replaces. The world, the people, the effects, the emotes and the selection marker are pixel art from
/// <see cref="SpriteCatalog"/> now. The vertex buffer is reused, so drawing allocates nothing per frame.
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
}
