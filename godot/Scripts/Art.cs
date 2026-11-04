using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// Procedural placeholder art (no binary assets): little people, houses, temple, stockpile, trees, rocks and
/// crops drawn from primitives. Shared by the town view, the villager layer and the legend so they always match.
/// Vertex buffers are reused, so drawing allocates nothing per frame.
/// </summary>
public static class Art
{
    private static readonly Vector2[] Tri = new Vector2[3];
    private static readonly Vector2[] Quad = new Vector2[4];

    public static readonly Color Shadow = new(0, 0, 0, 0.28f);
    public static readonly Color Outline = new(0.12f, 0.09f, 0.07f, 0.9f);
    public static readonly Color Skin = new(0.96f, 0.8f, 0.64f);
    public static readonly Color Wall = new(0.9f, 0.82f, 0.66f);
    public static readonly Color Door = new(0.42f, 0.27f, 0.16f);
    public static readonly Color WindowDark = new(0.25f, 0.3f, 0.38f);
    public static readonly Color WindowLit = new(1f, 0.86f, 0.45f);
    public static readonly Color Soil = new(0.45f, 0.33f, 0.2f);
    public static readonly Color CropGreen = new(0.45f, 0.72f, 0.28f);
    public static readonly Color CropDry = new(0.78f, 0.66f, 0.32f);
    public static readonly Color Path = new(0.7f, 0.62f, 0.45f, 0.55f);

    private static readonly Color[] Roofs =
    [
        new(0.72f, 0.28f, 0.22f), new(0.6f, 0.35f, 0.25f), new(0.76f, 0.45f, 0.24f), new(0.5f, 0.32f, 0.3f), new(0.66f, 0.24f, 0.3f),
    ];

    private static readonly Color[] Hair =
    [
        new(0.25f, 0.16f, 0.1f), new(0.55f, 0.35f, 0.15f), new(0.9f, 0.75f, 0.4f), new(0.12f, 0.1f, 0.1f), new(0.7f, 0.3f, 0.15f),
    ];

    public static Color RoofFor(int id) => Roofs[(int)((uint)id * 2654435761u % (uint)Roofs.Length)];

    public static Color HairFor(int id) => Hair[(int)(((uint)id * 40503u) % (uint)Hair.Length)];

    public static void Ellipse(CanvasItem c, Vector2 centre, float rx, float ry, Color colour)
    {
        if (rx <= 0 || ry <= 0)
        {
            return;
        }

        c.DrawSetTransform(centre, 0, new Vector2(1, ry / rx));
        c.DrawCircle(Vector2.Zero, rx, colour);
        c.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    public static void Triangle(CanvasItem c, Vector2 a, Vector2 b, Vector2 d, Color colour)
    {
        Tri[0] = a;
        Tri[1] = b;
        Tri[2] = d;
        c.DrawColoredPolygon(Tri, colour);
    }

    public static void Polygon4(CanvasItem c, Vector2 a, Vector2 b, Vector2 d, Vector2 e, Color colour)
    {
        Quad[0] = a;
        Quad[1] = b;
        Quad[2] = d;
        Quad[3] = e;
        c.DrawColoredPolygon(Quad, colour);
    }

    /// <summary>A cottage centred on <paramref name="centre"/> (ground level at the bottom). <paramref name="size"/> = tile size.</summary>
    public static void House(CanvasItem c, Vector2 centre, float size, Color roof, bool lit, float crowding)
    {
        var w = size * 0.78f;
        var h = size * 0.42f;
        var baseY = centre.Y + (size * 0.34f);
        Ellipse(c, new Vector2(centre.X + (size * 0.06f), baseY), w * 0.62f, size * 0.12f, Shadow);

        var wall = new Rect2(centre.X - (w / 2), baseY - h, w, h);
        c.DrawRect(wall, Wall.Lerp(new Color(1f, 0.55f, 0.5f), crowding * 0.6f));
        c.DrawRect(wall, Outline, false, 1);

        var roofTop = new Vector2(centre.X, baseY - h - (size * 0.4f));
        Triangle(c, new Vector2(wall.Position.X - (size * 0.08f), wall.Position.Y), new Vector2(wall.End.X + (size * 0.08f), wall.Position.Y), roofTop, roof);
        c.DrawLine(new Vector2(wall.Position.X - (size * 0.08f), wall.Position.Y), roofTop, Outline, 1);
        c.DrawLine(roofTop, new Vector2(wall.End.X + (size * 0.08f), wall.Position.Y), Outline, 1);

        var door = new Rect2(centre.X - (size * 0.08f), baseY - (h * 0.62f), size * 0.16f, h * 0.62f);
        c.DrawRect(door, Door);
        var window = new Rect2(centre.X + (size * 0.14f), baseY - (h * 0.75f), size * 0.15f, size * 0.13f);
        c.DrawRect(window, lit ? WindowLit : WindowDark);
        c.DrawRect(window, Outline, false, 1);
        var window2 = window with { Position = new Vector2(centre.X - (size * 0.29f), window.Position.Y) };
        c.DrawRect(window2, lit ? WindowLit : WindowDark);
        c.DrawRect(window2, Outline, false, 1);
    }

    /// <summary>Half-built house: low walls proportional to progress plus a scaffold.</summary>
    public static void ConstructionSite(CanvasItem c, Vector2 centre, float size, float progress)
    {
        var w = size * 0.78f;
        var h = size * 0.42f;
        var baseY = centre.Y + (size * 0.34f);
        Ellipse(c, new Vector2(centre.X, baseY), w * 0.6f, size * 0.1f, Shadow);
        var built = h * Mathf.Clamp(progress, 0, 1);
        c.DrawRect(new Rect2(centre.X - (w / 2), baseY - built, w, built), Wall.Darkened(0.1f));
        var scaffold = new Color(0.55f, 0.4f, 0.22f);
        var left = centre.X - (w / 2) - 2;
        var right = centre.X + (w / 2) + 2;
        var top = baseY - h - (size * 0.25f);
        c.DrawLine(new Vector2(left, baseY), new Vector2(left, top), scaffold, 2);
        c.DrawLine(new Vector2(right, baseY), new Vector2(right, top), scaffold, 2);
        c.DrawLine(new Vector2(left, top + 3), new Vector2(right, top + 3), scaffold, 2);
        c.DrawLine(new Vector2(left, baseY - (h / 2)), new Vector2(right, baseY - (h / 2)), scaffold, 1.5f);
        c.DrawLine(new Vector2(left, baseY), new Vector2(right, top + 3), scaffold, 1);
    }

    public static void Temple(CanvasItem c, Vector2 centre, float size)
    {
        var w = size * 1.05f;
        var h = size * 0.6f;
        var baseY = centre.Y + (size * 0.4f);
        Ellipse(c, new Vector2(centre.X + 3, baseY), w * 0.62f, size * 0.14f, Shadow);
        var body = new Rect2(centre.X - (w / 2), baseY - h, w, h);
        c.DrawRect(body, new Color(0.85f, 0.85f, 0.9f));
        c.DrawRect(body, Outline, false, 1);
        var roof = new Color(0.46f, 0.36f, 0.68f);
        Triangle(c, new Vector2(body.Position.X - 4, body.Position.Y), new Vector2(body.End.X + 4, body.Position.Y), new Vector2(centre.X, body.Position.Y - (size * 0.35f)), roof);
        var spire = new Rect2(centre.X - (size * 0.08f), body.Position.Y - (size * 0.75f), size * 0.16f, size * 0.42f);
        c.DrawRect(spire, new Color(0.8f, 0.8f, 0.86f));
        Triangle(c, new Vector2(spire.Position.X - 2, spire.Position.Y), new Vector2(spire.End.X + 2, spire.Position.Y), new Vector2(centre.X, spire.Position.Y - (size * 0.25f)), roof);
        c.DrawCircle(new Vector2(centre.X, spire.Position.Y - (size * 0.3f)), size * 0.06f, new Color(1f, 0.85f, 0.35f));
        c.DrawRect(new Rect2(centre.X - (size * 0.1f), baseY - (h * 0.55f), size * 0.2f, h * 0.55f), Door);
    }

    /// <summary>Crates and sacks; how many depends on <paramref name="fill"/> (0–1).</summary>
    public static void Stockpile(CanvasItem c, Vector2 centre, float size, float fill)
    {
        var baseY = centre.Y + (size * 0.3f);
        Ellipse(c, new Vector2(centre.X, baseY), size * 0.48f, size * 0.12f, Shadow);
        var items = Mathf.Clamp(Mathf.CeilToInt(fill * 6), 0, 6);
        var crate = new Color(0.64f, 0.44f, 0.24f);
        var sack = new Color(0.86f, 0.76f, 0.55f);
        var s = size * 0.24f;
        for (var i = 0; i < items; i++)
        {
            var row = i < 3 ? 0 : 1;
            var col = i < 3 ? i : i - 3;
            var x = centre.X - (s * 1.5f) + (col * s) + (row * s * 0.5f);
            var y = baseY - s - (row * s * 0.85f);
            if (i % 2 == 0)
            {
                var r = new Rect2(x, y, s * 0.95f, s * 0.95f);
                c.DrawRect(r, crate);
                c.DrawRect(r, Outline, false, 1);
                c.DrawLine(r.Position, r.End, Outline, 1);
            }
            else
            {
                Ellipse(c, new Vector2(x + (s * 0.47f), y + (s * 0.55f)), s * 0.5f, s * 0.42f, sack);
            }
        }

        if (items == 0)
        {
            c.DrawRect(new Rect2(centre.X - (s * 1.2f), baseY - 3, s * 2.4f, 3), crate.Darkened(0.3f));
        }
    }

    public static void Tree(CanvasItem c, Vector2 ground, float size, int variant)
    {
        var s = size * (0.8f + ((variant % 5) * 0.08f));
        Ellipse(c, ground + new Vector2(s * 0.12f, 0), s * 0.38f, s * 0.12f, Shadow);
        c.DrawRect(new Rect2(ground.X - (s * 0.06f), ground.Y - (s * 0.45f), s * 0.12f, s * 0.45f), new Color(0.42f, 0.28f, 0.16f));
        var green = variant % 3 == 0 ? new Color(0.25f, 0.5f, 0.24f) : variant % 3 == 1 ? new Color(0.3f, 0.56f, 0.26f) : new Color(0.22f, 0.45f, 0.3f);
        if (variant % 4 == 0)
        {
            // Pine.
            Triangle(c, ground + new Vector2(-s * 0.32f, -s * 0.3f), ground + new Vector2(s * 0.32f, -s * 0.3f), ground + new Vector2(0, -s * 1.05f), green);
            Triangle(c, ground + new Vector2(-s * 0.26f, -s * 0.6f), ground + new Vector2(s * 0.26f, -s * 0.6f), ground + new Vector2(0, -s * 1.25f), green.Lightened(0.08f));
        }
        else
        {
            c.DrawCircle(ground + new Vector2(0, -s * 0.62f), s * 0.3f, green);
            c.DrawCircle(ground + new Vector2(-s * 0.16f, -s * 0.52f), s * 0.22f, green.Darkened(0.08f));
            c.DrawCircle(ground + new Vector2(s * 0.12f, -s * 0.75f), s * 0.18f, green.Lightened(0.12f));
        }
    }

    public static void Rock(CanvasItem c, Vector2 ground, float size, int variant)
    {
        var s = size * (0.25f + ((variant % 3) * 0.06f));
        Ellipse(c, ground, s * 0.9f, s * 0.3f, Shadow);
        var grey = new Color(0.55f, 0.56f, 0.58f);
        Polygon4(c, ground + new Vector2(-s, 0), ground + new Vector2(-s * 0.6f, -s * 0.75f), ground + new Vector2(s * 0.5f, -s * 0.8f), ground + new Vector2(s, 0), grey);
        c.DrawLine(ground + new Vector2(-s * 0.6f, -s * 0.75f), ground + new Vector2(s * 0.5f, -s * 0.8f), grey.Lightened(0.25f), 1.5f);
    }

    /// <summary>Crop rows over a field rect; colour and density follow the harvest (season factor around 1).</summary>
    public static void Crops(CanvasItem c, Rect2 rect, float tile, double season)
    {
        c.DrawRect(rect, Soil);
        var t = Mathf.Clamp((float)((season - 0.6) / 0.8), 0, 1);
        var crop = CropDry.Lerp(CropGreen, t);
        var rowGap = tile * 0.33f;
        var plant = tile * (0.06f + (0.08f * t));
        for (var y = rect.Position.Y + (rowGap / 2); y < rect.End.Y; y += rowGap)
        {
            c.DrawLine(new Vector2(rect.Position.X + 2, y), new Vector2(rect.End.X - 2, y), crop.Darkened(0.35f), 1);
            for (var x = rect.Position.X + (tile * 0.2f); x < rect.End.X - 2; x += tile * 0.25f)
            {
                c.DrawCircle(new Vector2(x, y - (plant * 0.6f)), plant, crop);
            }
        }
    }

    /// <summary>
    /// A little person standing at <paramref name="feet"/>. <paramref name="size"/> = tile size;
    /// <paramref name="facing"/> = ±1; <paramref name="walkPhase"/> animates legs and bob while moving.
    /// </summary>
    public static void Person(CanvasItem c, Vector2 feet, float size, LifeStage stage, Sex sex, int id, float facing,
        float walkPhase, bool moving, Activity activity, float flash, bool highlighted, double time)
    {
        var s = size / 28f * (stage == LifeStage.Child ? 0.72f : 1f);
        var bob = moving ? Mathf.Abs(Mathf.Sin(walkPhase)) * 1.6f * s : 0;
        Ellipse(c, feet, 6 * s, 2.4f * s, Shadow);
        if (highlighted)
        {
            Ellipse(c, feet, 8.5f * s, 3.6f * s, new Color(1, 1, 1, 0.55f));
        }

        var body = Palette.ForStage(stage);
        if (flash > 0)
        {
            body = body.Lerp(Palette.LawBroken, Mathf.Clamp(flash, 0, 1));
        }

        var legColour = new Color(0.25f, 0.2f, 0.18f);
        var swing = moving ? Mathf.Sin(walkPhase) * 2.6f * s : 0;
        var hipY = feet.Y - (5 * s) - bob;
        c.DrawLine(new Vector2(feet.X - (1.4f * s), hipY), new Vector2(feet.X - (1.4f * s) + swing, feet.Y), legColour, 1.8f * s);
        c.DrawLine(new Vector2(feet.X + (1.4f * s), hipY), new Vector2(feet.X + (1.4f * s) - swing, feet.Y), legColour, 1.8f * s);

        var torsoTop = hipY - (7 * s);
        c.DrawRect(new Rect2(feet.X - (3 * s), torsoTop, 6 * s, 7.5f * s), body);
        if (sex == Sex.Female)
        {
            Triangle(c, new Vector2(feet.X - (3.8f * s), hipY + (1.5f * s)), new Vector2(feet.X + (3.8f * s), hipY + (1.5f * s)), new Vector2(feet.X, torsoTop + (2 * s)), body.Darkened(0.12f));
        }

        Arms(c, feet, s, facing, torsoTop, activity, time, body);

        var head = new Vector2(feet.X, torsoTop - (3.4f * s));
        c.DrawCircle(head + new Vector2(0, -0.6f * s), 3.5f * s, HairFor(id));
        c.DrawCircle(head + new Vector2(facing * 0.4f * s, 0.3f * s), 3.1f * s, Skin);
        c.DrawCircle(head + new Vector2(facing * 1.5f * s, 0), 0.6f * s, Outline);
        if (stage == LifeStage.Elder)
        {
            c.DrawArc(head + new Vector2(0, -0.6f * s), 3.6f * s, Mathf.Pi * 1.1f, Mathf.Pi * 1.9f, 8, new Color(0.92f, 0.92f, 0.95f), 1.4f * s);
        }

        if (activity == Activity.Worship)
        {
            c.DrawArc(head, 5.2f * s, 0, Mathf.Tau, 16, new Color(1f, 0.88f, 0.4f, 0.75f), 1.2f * s);
        }

        if (activity == Activity.Socialise && ((int)(time * 1.5 + id) % 4 == 0))
        {
            var bubble = head + new Vector2(facing * 6 * s, -6 * s);
            Ellipse(c, bubble, 4 * s, 2.6f * s, new Color(1, 1, 1, 0.9f));
            for (var i = -1; i <= 1; i++)
            {
                c.DrawCircle(bubble + new Vector2(i * 1.5f * s, 0), 0.5f * s, Outline);
            }
        }
    }

    private static void Arms(CanvasItem c, Vector2 feet, float s, float facing, float torsoTop, Activity activity, double time, Color body)
    {
        var shoulder = new Vector2(feet.X, torsoTop + (1.2f * s));
        var arm = body.Darkened(0.2f);
        var w = 1.5f * s;
        switch (activity)
        {
            case Activity.Worship:
                c.DrawLine(shoulder + new Vector2(-2.5f * s, 0), shoulder + new Vector2(-4.5f * s, -6 * s), arm, w);
                c.DrawLine(shoulder + new Vector2(2.5f * s, 0), shoulder + new Vector2(4.5f * s, -6 * s), arm, w);
                break;
            case Activity.Build:
            {
                var hit = Mathf.Sin((float)time * 9) * 3 * s;
                var hand = shoulder + new Vector2(facing * 4.5f * s, -2 * s + hit);
                c.DrawLine(shoulder + new Vector2(facing * 2.5f * s, 0), hand, arm, w);
                c.DrawLine(hand, hand + new Vector2(facing * 1.5f * s, -4 * s), new Color(0.5f, 0.35f, 0.2f), 1.2f * s);
                c.DrawRect(new Rect2(hand.X + (facing * 0.2f * s) - (1.5f * s), hand.Y - (5.5f * s), 3.5f * s, 1.8f * s), new Color(0.45f, 0.45f, 0.5f));
                break;
            }

            case Activity.GatherFood:
            {
                var hand = shoulder + new Vector2(facing * 4 * s, 4 * s);
                c.DrawLine(shoulder + new Vector2(facing * 2.5f * s, 0), hand, arm, w);
                var basket = new Rect2(hand.X - (2.2f * s), hand.Y - (0.5f * s), 4.4f * s, 3 * s);
                c.DrawRect(basket, new Color(0.6f, 0.42f, 0.2f));
                c.DrawCircle(new Vector2(basket.GetCenter().X, basket.Position.Y), 1.6f * s, new Color(0.85f, 0.6f, 0.2f));
                break;
            }

            case Activity.Eat:
            case Activity.StealFood:
            {
                var hand = shoulder + new Vector2(facing * 3.5f * s, 2 * s);
                c.DrawLine(shoulder + new Vector2(facing * 2.5f * s, 0), hand, arm, w);
                if (activity == Activity.StealFood)
                {
                    Ellipse(c, hand + new Vector2(facing * 1.5f * s, 1.5f * s), 2.8f * s, 2.4f * s, new Color(0.35f, 0.25f, 0.2f));
                    c.DrawArc(hand + new Vector2(facing * 1.5f * s, 1.5f * s), 2.9f * s, 0, Mathf.Tau, 10, Palette.LawBroken, 0.8f * s);
                }
                else
                {
                    c.DrawArc(hand + new Vector2(0, 0.5f * s), 2.2f * s, 0, Mathf.Pi, 8, new Color(0.9f, 0.9f, 0.85f), 1.3f * s);
                }

                break;
            }

            default:
                c.DrawLine(shoulder + new Vector2(-2.8f * s, 0), shoulder + new Vector2(-3.4f * s, 5 * s), arm, w);
                c.DrawLine(shoulder + new Vector2(2.8f * s, 0), shoulder + new Vector2(3.4f * s, 5 * s), arm, w);
                break;
        }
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
