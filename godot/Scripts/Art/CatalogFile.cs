namespace StopPlayingGod;

/// <summary>JSON shape of <c>godot/art/catalog.json</c>: the sheets, the sprites by key, the tints by key and the people settings.</summary>
internal sealed record CatalogFile(
    int TilePixels,
    Dictionary<string, string> Sheets,
    Dictionary<string, CatalogSprite> Sprites,
    Dictionary<string, string[]> Tints,
    CatalogPeople? People);
