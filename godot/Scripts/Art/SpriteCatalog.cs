using System.Text.Json;
using Godot;

namespace StopPlayingGod;

/// <summary>
/// The only place that maps a game concept (<c>house.roof</c>, <c>crop.summer.2</c>, <c>temple</c>) to texture regions,
/// read from <c>godot/art/catalog.json</c> (design-v0.3 A7). Swapping art means changing that file. Loaded once per game;
/// an unknown key throws (never a silent blank), and <see cref="Validate"/> lists every key or tint the game needs but
/// the file lacks.
/// </summary>
public sealed class SpriteCatalog
{
    public const string DefaultPath = "res://art/catalog.json";

    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };

    private readonly Dictionary<string, SpriteSet> _sprites = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Color[]> _tints = new(StringComparer.Ordinal);
    private readonly string _source;

    private SpriteCatalog(string source, int tilePixels, CatalogPeople? people)
    {
        _source = source;
        TilePixels = tilePixels;
        People = people ?? new CatalogPeople(0, 0, 0);
    }

    /// <summary>Crowd cap, child scale and emote budget (presentation settings that live with the art, D92, D93).</summary>
    public CatalogPeople People { get; }

    /// <summary>Source tile size in pixels (16 for the Tiny family).</summary>
    public int TilePixels { get; }

    public IEnumerable<string> Keys => _sprites.Keys;

    public static SpriteCatalog Load(string path = DefaultPath)
    {
        var text = Godot.FileAccess.GetFileAsString(path);
        if (string.IsNullOrEmpty(text))
        {
            throw new InvalidOperationException($"Sprite catalog {path} is missing or empty ({Godot.FileAccess.GetOpenError()})");
        }

        var file = JsonSerializer.Deserialize<CatalogFile>(text, Json) ?? throw new InvalidOperationException($"Sprite catalog {path} is not valid");
        if (file.TilePixels <= 0)
        {
            throw new InvalidOperationException($"Sprite catalog {path}: tilePixels must be positive");
        }

        var catalog = new SpriteCatalog(path, file.TilePixels, file.People);
        var sheets = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
        foreach (var (name, source) in file.Sheets)
        {
            sheets[name] = source.StartsWith("generated:", StringComparison.Ordinal)
                ? GeneratedArt.Create(source["generated:".Length..], file.TilePixels)
                : GD.Load<Texture2D>(source) ?? throw new InvalidOperationException($"Sprite catalog {path}: sheet '{name}' ({source}) does not load");
        }

        foreach (var (key, sprite) in file.Sprites)
        {
            catalog._sprites[key] = catalog.Build(key, sprite, sheets);
        }

        foreach (var (key, colours) in file.Tints)
        {
            catalog._tints[key] = colours.Select(c => new Color(c)).ToArray();
        }

        return catalog;
    }

    public bool Has(string key) => _sprites.ContainsKey(key);

    /// <summary>The sprite for <paramref name="key"/>; throws if the catalog has none.</summary>
    public SpriteSet Get(string key) =>
        _sprites.TryGetValue(key, out var sprite) ? sprite : throw new KeyNotFoundException($"Sprite catalog {_source} has no sprite '{key}'");

    /// <summary>The variants <c>family.0</c>, <c>family.1</c> … in order (at least one, or it throws).</summary>
    public IReadOnlyList<SpriteSet> Family(string family)
    {
        var list = new List<SpriteSet>();
        while (_sprites.TryGetValue($"{family}.{list.Count}", out var sprite))
        {
            list.Add(sprite);
        }

        return list.Count > 0 ? list : throw new KeyNotFoundException($"Sprite catalog {_source} has no '{family}.0'");
    }

    /// <summary>Tint <paramref name="index"/> of <paramref name="key"/> (wrapping); throws if the catalog has none.</summary>
    public Color Tint(string key, int index = 0)
    {
        if (!_tints.TryGetValue(key, out var colours) || colours.Length == 0)
        {
            throw new KeyNotFoundException($"Sprite catalog {_source} has no tint '{key}'");
        }

        return colours[(int)((uint)index % (uint)colours.Length)];
    }

    /// <summary>Everything the game asks for that the file lacks or gets wrong; empty when the catalog is complete.</summary>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();
        problems.AddRange(SpriteKeys.Singles.Where(k => !Has(k)).Select(k => $"missing sprite '{k}'"));
        problems.AddRange(SpriteKeys.Families.Where(f => !Has($"{f}.0")).Select(f => $"missing sprite '{f}.0'"));
        problems.AddRange(SpriteKeys.Tints.Where(t => !_tints.ContainsKey(t)).Select(t => $"missing tint '{t}'"));
        foreach (var family in SpriteKeys.TileFamilies.Where(f => Has($"{f}.0")))
        {
            problems.AddRange(Family(family).Where(s => !s.IsSingleTile).Select(_ => $"'{family}' must be single tiles (it is a terrain cell)"));
        }

        foreach (var body in SpriteKeys.Bodies.Where(f => Has($"{f}.0")))
        {
            problems.AddRange(Family(body).Where(s => !s.IsSingleTile).Select(_ => $"'{body}' must be single tiles (the palette shader reads rows inside one tile)"));
        }

        if (People.CrowdCap < 1 || People.ChildScale is <= 0.3f or > 1 || People.EmoteBudget < 1)
        {
            problems.Add("people: crowdCap and emoteBudget must be at least 1 and childScale in (0.3, 1]");
        }

        var crops = SpriteKeys.CropBySeason.Where(f => Has($"{f}.0")).Select(f => Family(f).Count).Distinct().Count();
        if (crops > 1)
        {
            problems.Add("every season needs the same number of crops (one per crop kind)");
        }

        return problems;
    }

    private SpriteSet Build(string key, CatalogSprite sprite, Dictionary<string, Texture2D> sheets)
    {
        if (sprite.Pieces is { Length: > 0 } pieces)
        {
            if (sprite.Size is not [> 0 and var w, > 0 and var h])
            {
                throw new InvalidOperationException($"Sprite catalog {_source}: composite '{key}' needs a size [w, h]");
            }

            return new SpriteSet(new Vector2(w, h), pieces.Select(p => Piece(key, sheets, p.Sheet, p.Tile, new Vector2(p.X, p.Y)) with { Scale = p.Scale ?? 1 }).ToArray());
        }

        if (sprite is { Sheet: { } sheet, Tile: { } tile })
        {
            var piece = Piece(key, sheets, sheet, tile, Vector2.Zero);
            return new SpriteSet(piece.Region.Size, [piece]);
        }

        throw new InvalidOperationException($"Sprite catalog {_source}: '{key}' needs either sheet + tile or size + pieces");
    }

    private SpritePiece Piece(string key, Dictionary<string, Texture2D> sheets, string sheet, int tile, Vector2 offset)
    {
        if (!sheets.TryGetValue(sheet, out var texture))
        {
            throw new InvalidOperationException($"Sprite catalog {_source}: '{key}' uses unknown sheet '{sheet}'");
        }

        var size = texture.GetSize();
        var columns = (int)size.X / TilePixels;
        var region = new Rect2((tile % Math.Max(1, columns)) * TilePixels, (tile / Math.Max(1, columns)) * TilePixels, TilePixels, TilePixels);
        if (tile < 0 || columns <= 0 || region.End.X > size.X || region.End.Y > size.Y)
        {
            throw new InvalidOperationException($"Sprite catalog {_source}: '{key}' tile {tile} is outside sheet '{sheet}' ({size.X}×{size.Y})");
        }

        return new SpritePiece(texture, region, offset);
    }
}
