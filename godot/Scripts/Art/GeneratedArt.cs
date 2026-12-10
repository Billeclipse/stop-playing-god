using Godot;

namespace StopPlayingGod;

/// <summary>
/// The few tiles the Tiny family does not have, drawn once in code in the family's palette (docs/art-inventory.md):
/// the river's water (two tiles, as in the G0 spike), a lit window that sits exactly on the window of the house
/// walls (Tiny Town 84) and the effect tiles of <see cref="FxPixels"/> (D93). The catalog names them as
/// <c>generated:water</c> / <c>generated:window</c> / <c>generated:fx</c> sheets.
/// </summary>
public static class GeneratedArt
{
    /// <summary>The texture for a <c>generated:&lt;name&gt;</c> sheet.</summary>
    public static Texture2D Create(string name, int tile) => name switch
    {
        "water" => Water(tile),
        "window" => LitWindow(tile),
        "fx" => Effects(tile),
        _ => throw new InvalidOperationException($"Unknown generated sheet '{name}' (known: water, window, fx)"),
    };

    /// <summary>The effect tiles of <see cref="FxPixels"/> in one row (flames, smoke, sparkles, bolt, beam, torch, glow, marker).</summary>
    private static ImageTexture Effects(int tile)
    {
        var tiles = FxPixels.Tiles;
        var image = Image.CreateEmpty(tile * tiles.Count, tile, false, Image.Format.Rgba8);
        image.Fill(new Color(0, 0, 0, 0));
        for (var t = 0; t < tiles.Count; t++)
        {
            var (start, rows) = tiles[t];
            for (var r = 0; r < rows.Length; r++)
            {
                if (rows[r].Length != tile || start + r >= tile)
                {
                    throw new InvalidOperationException($"FxPixels tile {t} row {start + r} is not {tile} pixels inside the tile");
                }

                for (var x = 0; x < tile; x++)
                {
                    image.SetPixel((t * tile) + x, start + r, FxPixels.Colour(rows[r][x]));
                }
            }
        }

        var centre = (tile - 1) / 2f;
        for (var y = 0; y < tile; y++)
        {
            for (var x = 0; x < tile; x++)
            {
                var alpha = FxPixels.GlowRing(new Vector2(x - centre, y - centre).Length());
                image.SetPixel((FxPixels.GlowTile * tile) + x, y, new Color(1, 1, 1, alpha));
            }
        }

        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Two water tiles side by side: deep blue with short light ripples, offset between the two.</summary>
    private static ImageTexture Water(int tile)
    {
        var image = Image.CreateEmpty(tile * 2, tile, false, Image.Format.Rgba8);
        var deep = new Color("4f8fba");
        var light = new Color("73b7dc");
        image.Fill(deep);
        for (var t = 0; t < 2; t++)
        {
            for (var k = 0; k < 3; k++)
            {
                var y = 3 + (k * 5) + t;
                var x0 = ((k * 7) + (t * 5)) % 10;
                for (var x = x0; x < x0 + 4; x++)
                {
                    image.SetPixel((t * tile) + x, y, light);
                }
            }
        }

        return ImageTexture.CreateFromImage(image);
    }

    /// <summary>Warm light in the two panes of Tiny Town tile 84's window (pixels x 5–6 and 9–10, y 5–10); the rest is clear.</summary>
    private static ImageTexture LitWindow(int tile)
    {
        var image = Image.CreateEmpty(tile, tile, false, Image.Format.Rgba8);
        image.Fill(new Color(0, 0, 0, 0));
        var bright = new Color("fbe27a");
        var warm = new Color("f2a93b");
        foreach (var x in new[] { 5, 6, 9, 10 })
        {
            for (var y = 5; y <= 10; y++)
            {
                image.SetPixel(x, y, y <= 7 ? bright : warm);
            }
        }

        return ImageTexture.CreateFromImage(image);
    }
}
