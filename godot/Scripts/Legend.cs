using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// A small key to the shapes on the map (people by age, houses, crowded houses, temple, stockpile, plaza,
/// building site, fields), drawn with the same <see cref="Art"/> as the map. Press L to hide/show.
/// </summary>
public sealed partial class Legend : Control
{
    private const float Row = 22;

    private static readonly string[] Labels =
    [
        "Child · adult · elder", "House (lit = someone home)", "Crowded house (badge = residents)", "Temple",
        "Stockpile (crates = food)", "Plaza", "Building site", "Fields (green = good harvest)", "Broke a law",
    ];

    public Legend()
    {
        CustomMinimumSize = new Vector2(232, (Labels.Length * Row) + 12);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Palette.Panel with { A = 0.82f });
        var font = ThemeDB.FallbackFont;
        for (var i = 0; i < Labels.Length; i++)
        {
            var y = 8 + (i * Row);
            var icon = new Vector2(22, y + 14);
            DrawIcon(i, icon);
            DrawString(font, new Vector2(48, y + 15), Labels[i], HorizontalAlignment.Left, -1, 12, Palette.TextDim);
        }
    }

    private void DrawIcon(int i, Vector2 at)
    {
        const float s = 20;
        switch (i)
        {
            case 0:
                Art.Person(this, at + new Vector2(-9, 3), s, LifeStage.Child, Sex.Female, 3, 1, 0, false, Activity.Idle, 0, false, 0);
                Art.Person(this, at + new Vector2(0, 3), s, LifeStage.Adult, Sex.Male, 4, 1, 0, false, Activity.Idle, 0, false, 0);
                Art.Person(this, at + new Vector2(9, 3), s, LifeStage.Elder, Sex.Female, 5, -1, 0, false, Activity.Idle, 0, false, 0);
                break;
            case 1: Art.House(this, at + new Vector2(0, -3), s, Art.RoofFor(1), true, 0); break;
            case 2:
                Art.House(this, at + new Vector2(0, -3), s, Art.RoofFor(2), false, 1);
                DrawCircle(at + new Vector2(8, -10), 4, Palette.Warning);
                break;
            case 3: Art.Temple(this, at + new Vector2(0, -2), s * 0.8f); break;
            case 4: Art.Stockpile(this, at + new Vector2(0, -3), s, 0.8f); break;
            case 5: DrawCircle(at + new Vector2(0, -4), 8, new Color(0.6f, 0.56f, 0.48f)); break;
            case 6: Art.ConstructionSite(this, at + new Vector2(0, -3), s, 0.5f); break;
            case 7: Art.Crops(this, new Rect2(at + new Vector2(-10, -12), new Vector2(20, 14)), s, 1.3); break;
            case 8: Art.LawBrokenIcon(this, at + new Vector2(0, 16), 22, 1); break;
        }
    }
}
