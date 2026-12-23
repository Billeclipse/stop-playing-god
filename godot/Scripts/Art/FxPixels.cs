using Godot;

namespace StopPlayingGod;

/// <summary>
/// Pixel maps for the effect tiles the Tiny family does not have (D90: no fire, smoke, lightning, sparkles, torches or
/// a selection marker), drawn in the family's own colours so they sit with the Kenney art (D93). Each tile is a list of
/// 16-character rows starting at a row; one character is one source pixel. <see cref="GeneratedArt"/> paints them into
/// the <c>generated:fx</c> sheet once at load. Read-only data.
/// </summary>
public static class FxPixels
{
    /// <summary>Tiles of the sheet in order: index = catalog tile number.</summary>
    public static readonly IReadOnlyList<(int Row, string[] Rows)> Tiles =
    [
        // 0, 1: flames (red rim, orange, amber, yellow core) – two frames that flicker.
        (4, [
            ".......r........",
            ".......rr.......",
            "......rro.......",
            "......royr......",
            ".....royyr......",
            ".....royYor.....",
            "....royYYyr.....",
            "....royYYyor....",
            "....royYWYor....",
            "....rryYYyrr....",
            ".....rrooorr....",
            "......rrrrr.....",
        ]),
        (5, [
            "........r.......",
            ".......rr.......",
            ".......orr......",
            "......ryor......",
            "......ryyor.....",
            ".....royYyr.....",
            "....royYYyor....",
            "....royYWYor....",
            "....rryYYyrr....",
            ".....rroooor....",
            "......rrrrr.....",
        ]),

        // 2, 3: smoke puffs, small and big (greys of the family's stone).
        (6, [
            "......GGG.......",
            ".....GggGG......",
            ".....ggggg......",
            ".....dgggd......",
            "......ddd.......",
        ]),
        (4, [
            "......GGG.......",
            "....GGGggG......",
            "...GgggggGG.....",
            "...gggggggGG....",
            "..ggggggggggG...",
            "..dgggggggggg...",
            "..ddggggggggd...",
            "...ddggggddd....",
            "....ddddddd.....",
        ]),

        // 4, 5: sparkles – a plus and a small diamond.
        (6, [
            "........Y.......",
            "........Y.......",
            "......YYWYY.....",
            "........Y.......",
            "........Y.......",
        ]),
        (7, [
            "........Y.......",
            ".......YWY......",
            "........Y.......",
        ]),

        // 6: dust kicked up where the lightning struck.
        (7, [
            "......TTT.......",
            ".....TttTT......",
            "....tttttTt.....",
            ".....tttttt.....",
        ]),

        // 7, 8, 9: the lightning bolt – top, middle (repeats), and the forked strike at the bottom.
        (0, [
            ".....bWb........",
            ".....bWWb.......",
            "......bWWb......",
            "......bWWb......",
            ".......bWWb.....",
            ".......bWWb.....",
            "........bWWb....",
            "........bWWb....",
            ".......bWWb.....",
            "......bWWb......",
            ".....bWWb.......",
            "....bWWb........",
            "....bWWb........",
            ".....bWWb.......",
            ".....bWWb.......",
            "......bWWb......",
        ]),
        (0, [
            "......bWWb......",
            ".......bWWb.....",
            ".......bWWb.....",
            "........bWWb....",
            ".........bWWb...",
            ".........bWWb...",
            "........bWWb....",
            ".......bWWb.....",
            "......bWWb......",
            ".....bWWb.......",
            "....bWWb........",
            "....bWWb........",
            ".....bWWb.......",
            ".....bWWb.......",
            "......bWWb......",
            "......bWWb......",
        ]),
        (0, [
            "......bWWb......",
            ".......bWWb.....",
            ".......bWWb.....",
            "........bWWb....",
            "........bWWb....",
            ".......bWWb.....",
            "......bWWb......",
            "......bWWb......",
            ".....bWWWb.b....",
            ".....bWWb...b...",
            "......bWWb...b..",
            ".......bWWb..b..",
            ".......bWWb.....",
            "......bWWb......",
            "......bWWb......",
            ".......bb.......",
        ]),

        // 10: a column of light (tiles vertically) for Inspire.
        (0, Enumerable.Repeat("...1122332211...", 16).ToArray()),

        // 11, 12: a torch on a stick, two flame frames.
        (3, [
            "........r.......",
            ".......rr.......",
            ".......ryr......",
            "......ryYr......",
            "......ryYyr.....",
            "......rYWyr.....",
            "......sSSs......",
            ".......Ss.......",
            ".......Ss.......",
            ".......Ss.......",
            ".......Ss.......",
            ".......Ss.......",
            ".......ss.......",
        ]),
        (3, [
            ".......r........",
            ".......rr.......",
            "......ryr.......",
            "......rYyr......",
            ".....ryYyr......",
            "......rWYyr.....",
            "......sSSs......",
            ".......Ss.......",
            ".......Ss.......",
            ".......Ss.......",
            ".......Ss.......",
            ".......Ss.......",
            ".......ss.......",
        ]),

        // 13: an ember / spark.
        (7, [
            ".......Yy.......",
            ".......yo.......",
        ]),

        // 14: a soft round glow in three steps (tinted by the caller); see GlowRing.
        (0, []),

        // 15: the selection marker – a crisp arrow pointing down at the selected villager.
        (5, [
            "....kkkkkkkkk...",
            "....kYYYYYYYk...",
            ".....kYYYYyk....",
            "......kYYyk.....",
            ".......kYk......",
            "........k.......",
        ]),

        // 16: the three dots of the gossip balloon, laid over the Emotes Pack's empty one.
        (6, [
            "...kk..kk..kk...",
            "...kk..kk..kk...",
        ]),
    ];

    /// <summary>Index of the stepped round glow, which is computed rather than written out.</summary>
    public const int GlowTile = 14;

    /// <summary>The colour of one pixel-map character (the Tiny family's palette), or transparent.</summary>
    public static Color Colour(char c) => c switch
    {
        'k' => new Color("3f2631"),
        'r' => new Color("e84537"),
        'o' => new Color("e38628"),
        'y' => new Color("feae34"),
        'Y' => new Color("fee761"),
        'W' => new Color("ffffff"),
        'd' => new Color("5a6988"),
        'g' => new Color("8b9bb4"),
        'G' => new Color("c0cbdc"),
        't' => new Color("dfa988"),
        'T' => new Color("f3cdac"),
        'b' => new Color("99d8f8"),
        's' => new Color("763b36"),
        'S' => new Color("b86542"),
        '1' => new Color(1, 0.97f, 0.85f, 0.25f),
        '2' => new Color(1, 0.97f, 0.85f, 0.5f),
        '3' => new Color(1, 0.97f, 0.85f, 0.8f),
        '.' => new Color(0, 0, 0, 0),
        _ => throw new InvalidOperationException($"FxPixels: unknown pixel '{c}'"),
    };

    /// <summary>Alpha of the stepped glow at a distance from its centre (three hard steps, no smooth gradient).</summary>
    public static float GlowRing(float distance) => distance switch
    {
        < 3.5f => 0.55f,
        < 5.5f => 0.3f,
        < 7.6f => 0.14f,
        _ => 0,
    };
}
