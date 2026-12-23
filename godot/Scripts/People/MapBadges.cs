using Godot;

namespace StopPlayingGod;

/// <summary>
/// The numbers on the map – every occupied house's resident count and the crowd cap's "+N" per cluster – as crisp text
/// in one badge style (D92). Lives in a <c>CanvasLayer</c> inside the map viewport, so it draws in that viewport's
/// physical pixels (never scaled with the camera, never tinted by the night) at a fixed on-screen size at every zoom.
/// Since G4 (D94) the numbers are KenPixel at 16 logical px – 2 × its 8 px grid, so digits are 14 px tall at 1280×720
/// and exactly 3 × the grid at 1920×1080. House counts are white up to capacity, amber over it, red at 1.5× or more.
/// </summary>
public sealed partial class MapBadges : Node2D
{
    /// <summary>KenPixel size in logical pixels (2 × the font's 8 px grid; digits 14 px tall at 720p).</summary>
    public const int FontSize = 16;

    /// <summary>KenPixel's capitals and digits are 7 of its 8 grid rows tall; its ascent leaves room for accents above.</summary>
    private const float CapHeight = 7f / 8f;

    private static readonly Color Background = new(0.08f, 0.08f, 0.1f, 0.82f);
    private static readonly Color Border = new(0, 0, 0, 0.9f);
    private static readonly Color Full = Colors.White;
    private static readonly Color Over = new(1f, 0.72f, 0.2f);
    private static readonly Color FarOver = new(1f, 0.32f, 0.26f);

    /// <summary>Kept: looking it up loads the theme, and doing that every draw now and then made Godot log "Handle is not initialized".</summary>
    private readonly Font _font = UiTheme.PixelFont;
    private readonly string[] _numbers = new string[1000];
    private readonly string[] _plus = new string[2000];
    private BuildingsLayer? _buildings;
    private Crowds? _crowds;

    /// <summary>Physical pixels per logical pixel of the map (1 at 1280×720, 1.5 at 1920×1080).</summary>
    public float PixelScale { get; set; } = 1;

    /// <summary>How many badges the last frame drew (the SmokeTest counts them).</summary>
    public int HouseBadgeCount { get; private set; }

    public int CrowdBadgeCount { get; private set; }

    /// <summary>The on-screen font size used last frame, in physical pixels.</summary>
    public int PhysicalFontSize { get; private set; }

    public void Bind(BuildingsLayer buildings, Crowds crowds)
    {
        _buildings = buildings;
        _crowds = crowds;
    }

    /// <summary>Colour of a house count: white ≤ capacity, amber over it, red at 1.5× or more.</summary>
    public static Color HouseColour(int residents, int capacity) =>
        residents <= capacity ? Full : residents >= capacity * 1.5f ? FarOver : Over;

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        HouseBadgeCount = 0;
        CrowdBadgeCount = 0;
        if (_buildings is null || _crowds is null)
        {
            return;
        }

        var size = Mathf.RoundToInt(FontSize * PixelScale);
        PhysicalFontSize = size;
        var toScreen = GetViewport().CanvasTransform;
        foreach (var badge in _buildings.HouseBadges)
        {
            Badge(_font, size, toScreen * badge.At, Number(badge.Residents), HouseColour(badge.Residents, badge.Capacity));
            HouseBadgeCount++;
        }

        foreach (var badge in _crowds.Badges)
        {
            Badge(_font, size, toScreen * badge.At, Plus(badge.Count), Full);
            CrowdBadgeCount++;
        }
    }

    private void Badge(Font font, int size, Vector2 centre, string text, Color colour)
    {
        var textSize = PixelTextSize(font, text, size);
        var pad = new Vector2(Mathf.Round(size * 0.25f), Mathf.Round(size * 0.19f));
        var rect = new Rect2((centre - ((textSize + (2 * pad)) / 2)).Round(), (textSize + (2 * pad)).Round());
        DrawRect(rect.Grow(1), Border);
        DrawRect(rect, Background);
        DrawString(font, new Vector2(rect.Position.X + pad.X, rect.Position.Y + pad.Y + PixelAscent(size)), text, HorizontalAlignment.Left, -1, size, colour);
    }

    /// <summary>The inked size of a KenPixel string: its advance less the one grid column of spacing after the last glyph, by its cap height.</summary>
    public static Vector2 PixelTextSize(Font font, string text, int size) =>
        new(font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X - (size / 8f), Mathf.Round(size * CapHeight));

    /// <summary>From the top of KenPixel's capitals to their baseline.</summary>
    public static float PixelAscent(int size) => Mathf.Round(size * CapHeight);

    /// <summary>Cached number strings (no per-frame string allocation).</summary>
    private string Number(int n) =>
        n is >= 0 and < 1000 ? _numbers[n] ??= n.ToString(System.Globalization.CultureInfo.InvariantCulture) : n.ToString(System.Globalization.CultureInfo.InvariantCulture);

    private string Plus(int n) =>
        n is >= 0 and < 2000 ? _plus[n] ??= $"+{n}" : $"+{n}";
}
