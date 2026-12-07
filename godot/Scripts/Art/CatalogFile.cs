namespace StopPlayingGod;

/// <summary>JSON shape of <c>godot/art/catalog.json</c>: the sheets, the sprites by key and the tints by key.</summary>
internal sealed record CatalogFile(
    int TilePixels,
    Dictionary<string, string> Sheets,
    Dictionary<string, CatalogSprite> Sprites,
    Dictionary<string, string[]> Tints);
