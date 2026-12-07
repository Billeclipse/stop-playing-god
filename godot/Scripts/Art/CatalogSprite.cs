namespace StopPlayingGod;

/// <summary>
/// JSON shape of one catalog entry: either one tile (<see cref="Sheet"/> + <see cref="Tile"/>) or a composite
/// (<see cref="Size"/> + <see cref="Pieces"/>).
/// </summary>
internal sealed record CatalogSprite(string? Sheet, int? Tile, int[]? Size, CatalogPiece[]? Pieces);
