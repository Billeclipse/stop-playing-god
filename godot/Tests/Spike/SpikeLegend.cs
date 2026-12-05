using Godot;
using Spg.Core.Model;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// A labelled sheet of every picture the pack gives the spike (house states, temple, stockpile, the six villager
/// bodies, the emotes), drawn in the side-panel area of each shot so a reviewer sees states the town may not show.
/// </summary>
public sealed partial class SpikeLegend : Node2D
{
    private const float Scale2 = 2;
    private const float Width = 284;

    private float _x;
    private float _y;
    private float _rowHeight;

    public SpikePack Pack { get; set; } = null!;

    public Font Font { get; set; } = ThemeDB.FallbackFont;

    public override void _Draw()
    {
        _x = 0;
        _y = 0;
        _rowHeight = 0;
        Title("Pack sheet");
        Composite("house", Pack.House, Scale2, new Color(1f, 0.55f, 0.45f));
        Composite("crowded", Pack.House, Scale2, new Color(0.8f, 0.85f, 1f), badge: "9");
        Composite("burning", Pack.House, Scale2, new Color(1f, 0.6f, 0.4f), flames: true);
        Composite("burned", Pack.Ruin, Scale2, Colors.White, Pack.RuinTint);
        for (var stage = 0; stage < 3; stage++)
        {
            Composite($"site {stage + 1}/3", Pack.Construction(stage), Scale2, Colors.White);
        }

        NewRow();
        Composite("temple", Pack.Temple, 1.5f, Colors.White);
        Stockpile(1);
        Stockpile(6);

        NewRow();
        Title("Fields by season: spring summer autumn winter");
        foreach (var column in new[] { 0, 2 })
        {
            for (var season = 0; season < 4; season++)
            {
                Crop(column, season);
            }
        }

        NewRow();
        Title("Villagers (child = adult at 75 %)");
        Person("man", LifeStage.Adult, Sex.Male, 2);
        Person("woman", LifeStage.Adult, Sex.Female, 2);
        Person("old man", LifeStage.Elder, Sex.Male, 2);
        Person("old woman", LifeStage.Elder, Sex.Female, 2);
        Person("boy", LifeStage.Child, Sex.Male, 2);
        Person("girl", LifeStage.Child, Sex.Female, 2);
        NewRow();
        Title("Emotes (missing = not drawn)");
        foreach (var kind in Enum.GetValues<SpikeEmote>())
        {
            Emote(kind);
        }
    }

    private void Title(string text)
    {
        NewRow();
        DrawString(Font, new Vector2(0, _y + 10), text, HorizontalAlignment.Left, -1, 11, new Color(0.85f, 0.85f, 0.9f));
        _y += 16;
    }

    private void NewRow()
    {
        if (_x > 0)
        {
            _y += _rowHeight + 14;
        }

        _x = 0;
        _rowHeight = 0;
    }

    private Vector2 Cell(float width, float height)
    {
        if (_x > 0 && _x + width > Width)
        {
            NewRow();
        }

        var at = new Vector2(_x, _y);
        _x += width + 8;
        _rowHeight = Mathf.Max(_rowHeight, height);
        DrawRect(new Rect2(at - new Vector2(2, 2), new Vector2(width + 4, height + 4)), new Color(0.42f, 0.62f, 0.35f)); // grass behind
        return at;
    }

    private void Label(Vector2 at, float height, string text) =>
        DrawString(Font, at + new Vector2(0, height + 10), text, HorizontalAlignment.Left, -1, 9, new Color(0.75f, 0.75f, 0.8f));

    private void Composite(string label, SpikeComposite c, float scale, Color roof, Color? tint = null, string? badge = null, bool flames = false)
    {
        scale = Mathf.Min(scale, 72f / c.Size.X); // Ninja buildings are wider: keep the sheet inside the panel
        var size = c.Size * scale;
        var at = Cell(size.X, size.Y);
        foreach (var piece in c.Pieces)
        {
            if (piece.Offset.X < 0 || piece.Offset.X >= c.Size.X)
            {
                continue; // gravestones beside the temple: keep the sheet tidy
            }

            var colour = (piece.Roof ? roof : Colors.White) * (tint ?? Colors.White);
            DrawTextureRectRegion(piece.Sprite.Texture, new Rect2(at + (piece.Offset * scale), piece.Sprite.Size * scale), piece.Sprite.Region, colour);
        }

        if (badge is not null)
        {
            DrawRect(new Rect2(at + new Vector2(size.X - 12, -2), new Vector2(14, 14)), new Color(0.85f, 0.15f, 0.12f));
            DrawString(Font, at + new Vector2(size.X - 8, 10), badge, HorizontalAlignment.Left, -1, 11, Colors.White);
        }

        if (flames)
        {
            for (var i = 0; i < 4; i++)
            {
                DrawRect(new Rect2(at + new Vector2(6 + (i * 15), -8 + (i % 2 * 3)), new Vector2(6, 12)), new Color(0.95f, 0.35f, 0.1f));
                DrawRect(new Rect2(at + new Vector2(8 + (i * 15), -3 + (i % 2 * 3)), new Vector2(2, 7)), new Color(1f, 0.85f, 0.3f));
            }
        }

        Label(at, size.Y, label);
    }

    private void Stockpile(int pieces)
    {
        var at = Cell(3 * 16 * 1.5f, 2 * 16 * 1.5f);
        for (var i = 0; i < pieces; i++)
        {
            var sprite = Pack.StockpilePiece(i);
            var p = at + new Vector2((i % 3) * 24, 24 - ((i / 3) * 9));
            DrawTextureRectRegion(sprite.Texture, new Rect2(p, new Vector2(24, 24)), sprite.Region);
        }

        Label(at, 48, $"food: {pieces}/6");
    }

    private void Crop(int column, int season)
    {
        var at = Cell(24, 24);
        var ground = Pack.FieldGround(column, 1, season);
        DrawTextureRectRegion(ground.Texture, new Rect2(at, new Vector2(24, 24)), ground.Region);
        if (Pack.Crop(column, season) is { } crop)
        {
            DrawTextureRectRegion(crop.Texture, new Rect2(at, new Vector2(24, 24)), crop.Region);
        }
    }

    private void Person(string label, LifeStage stage, Sex sex, int id)
    {
        var sprite = Pack.Person(stage, sex, id);
        var scale = 2 * (stage == LifeStage.Child ? 0.75f : 1);
        var at = Cell(32, 32);
        var size = sprite.Size * scale;
        DrawTextureRectRegion(sprite.Texture, new Rect2(at + new Vector2((32 - size.X) / 2, 32 - size.Y), size), sprite.Region);
        Label(at, 32, label);
    }

    private void Emote(SpikeEmote kind)
    {
        var at = Cell(26, 26);
        if (Pack.Emote(kind) is { } balloon)
        {
            DrawTextureRectRegion(balloon.Texture, new Rect2(at, balloon.Size * 1.5f), balloon.Region);
            if (Pack.EmoteIcon(kind) is { } icon)
            {
                DrawTextureRectRegion(icon.Texture, new Rect2(at + new Vector2(4.5f, 3), new Vector2(15, 15)), icon.Region);
            }
        }
        else
        {
            DrawString(Font, at + new Vector2(2, 16), "—", HorizontalAlignment.Left, -1, 12, new Color(0.9f, 0.4f, 0.4f));
        }

        Label(at, 24, kind.ToString().ToLowerInvariant());
    }
}
