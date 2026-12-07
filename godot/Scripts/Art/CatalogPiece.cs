namespace StopPlayingGod;

/// <summary>JSON shape of one piece of a composite sprite in <c>godot/art/catalog.json</c> (offset in source pixels).</summary>
internal sealed record CatalogPiece(string Sheet, int Tile, int X, int Y);
