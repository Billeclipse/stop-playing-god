using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// The procedural art that is left until v0.3 G2–G4 replace it (D91): the little people and the law-breaker's "!",
/// drawn from primitives and shared by the villager layer and the legend so they always match. The world (terrain,
/// fields, buildings) is pixel art from <see cref="SpriteCatalog"/> now. Vertex buffers are reused, so drawing
/// allocates nothing per frame.
/// </summary>
public static class Art
{
    private static readonly Vector2[] Tri = new Vector2[3];

    public static readonly Color Shadow = new(0, 0, 0, 0.28f);
    public static readonly Color Outline = new(0.12f, 0.09f, 0.07f, 0.9f);
    public static readonly Color Skin = new(0.96f, 0.8f, 0.64f);

    private static readonly Color[] Hair =
    [
        new(0.25f, 0.16f, 0.1f), new(0.55f, 0.35f, 0.15f), new(0.9f, 0.75f, 0.4f), new(0.12f, 0.1f, 0.1f), new(0.7f, 0.3f, 0.15f),
    ];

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
