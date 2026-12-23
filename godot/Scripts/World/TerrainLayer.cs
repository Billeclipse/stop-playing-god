using Godot;
using Spg.Core.Model;
using Spg.Core.World;

namespace StopPlayingGod;

/// <summary>
/// The ground of the valley as <c>TileMapLayer</c>s built once per world from <see cref="TownLayout"/> and the seed
/// (<see cref="TerrainPlan"/>): grass with variants and a few flowers, the road and doorsteps, the plaza and its well,
/// the river, the forest (a canopy with an irregular edge of three tree kinds and gaps), rocks, and the two field bands whose crops
/// change with Core's season. Only the crop layer is rewritten, four times a year; nothing here runs per frame.
/// </summary>
public sealed partial class TerrainLayer : Node2D
{
    private readonly TileMapLayer _ground = new() { Name = "Ground" };
    private readonly TileMapLayer _crops = new() { Name = "Crops" };
    private readonly TileMapLayer _decor = new() { Name = "Decor", YSortEnabled = true };
    private readonly Dictionary<Texture2D, TileSetAtlasSource> _sources = new();
    private readonly Dictionary<Texture2D, int> _sourceIds = new();
    private TileSet _tileSet = null!;
    private SpriteCatalog _catalog = null!;
    private TerrainPlan _plan = null!;
    private Cell[][] _cropsBySeason = [];
    private Cell[] _path = [];

    /// <summary>A sheet (source id) and atlas coordinates: what a <c>TileMapLayer</c> cell shows.</summary>
    private readonly record struct Cell(int Source, Vector2I Atlas);

    public TerrainLayer()
    {
        AddChild(_ground);
        AddChild(_crops);
        AddChild(_decor);
    }

    /// <summary>Lays out the whole valley for a new world (and drops the previous one).</summary>
    public void Build(TownLayout layout, long seed, SpriteCatalog catalog, TileMapping map, int season)
    {
        _catalog = catalog;
        _plan = new TerrainPlan(layout, seed);
        _sources.Clear();
        _sourceIds.Clear();
        _tileSet = new TileSet { TileSize = new Vector2I(catalog.TilePixels, catalog.TilePixels) };
        foreach (var layer in new[] { _ground, _crops, _decor })
        {
            layer.Clear();
            layer.TileSet = _tileSet;
            layer.Scale = new Vector2(map.ArtScale, map.ArtScale);
        }

        _cropsBySeason = SpriteKeys.CropBySeason.Select(Cells).ToArray();
        _path = Cells(SpriteKeys.Path);
        BuildGround();
        BuildDecor();
        SetSeason(season);
    }

    /// <summary>Shows the crops of Core's season index (0 spring sprouts … 3 winter's withered stalks).</summary>
    public void SetSeason(int season)
    {
        var crops = _cropsBySeason[Math.Clamp(season, 0, _cropsBySeason.Length - 1)];
        for (var y = 0; y < _plan.Height; y++)
        {
            for (var x = 0; x < _plan.Width; x++)
            {
                if (_plan.IsField(x, y))
                {
                    // One crop kind per column, so the bands read as rows of wheat, corn, cabbage …
                    Set(_crops, x, y, crops[(x + (crops.Length * 64)) % crops.Length]);
                }
            }
        }
    }

    /// <summary>A path tile in front of a house's door (the plot's row below).</summary>
    public void AddDoorstep(TilePos plot) => Set(_ground, plot.X, plot.Y + 1, _path[_plan.Hash(plot.X, plot.Y + 1) % 7 == 0 ? 1 % _path.Length : 0]);

    /// <summary>How many cells each layer holds (the smoke test checks the world was built).</summary>
    /// <summary>
    /// Trees, rocks, bushes and the well. Y-sorted per cell; <see cref="TownView"/> moves it into the y-sorted world node
    /// so people walk behind and in front of them (D92).
    /// </summary>
    public TileMapLayer Decor => _decor;

    /// <summary>True if the world has ground at this tile (elsewhere is the black background).</summary>
    public bool HasGround(Vector2I tile) => _ground.GetCellSourceId(tile) >= 0;

    public int CellCount => _ground.GetUsedCells().Count + _crops.GetUsedCells().Count + _decor.GetUsedCells().Count;

    private void BuildGround()
    {
        var grass = Cells(SpriteKeys.Grass);
        var flowers = Cells(SpriteKeys.Flowers);
        var water = Cells(SpriteKeys.Water);
        var top = Cells(SpriteKeys.SoilTop);
        var mid = Cells(SpriteKeys.SoilMid);
        var bottom = Cells(SpriteKeys.SoilBottom);
        var plaza = SpriteKeys.Plaza.Select(Single).ToArray();
        for (var y = -TerrainPlan.BorderY; y < _plan.Height + TerrainPlan.BorderY; y++)
        {
            for (var x = -TerrainPlan.BorderX; x < _plan.Width + TerrainPlan.BorderX; x++)
            {
                var hash = _plan.Hash(x, y);
                Cell cell;
                if (_plan.IsRiver(x, y))
                {
                    cell = water[hash % water.Length];
                }
                else if (_plan.IsField(x, y))
                {
                    var row = y == 0 ? top : y == _plan.Height - 1 ? bottom : mid;
                    cell = row[x % row.Length];
                }
                else if (_plan.IsPlaza(x, y))
                {
                    cell = plaza[((y - _plan.Plaza.Y + 1) * 3) + (x - _plan.Plaza.X + 1)];
                }
                else if (_plan.IsRoad(x, y))
                {
                    cell = _path[hash % 9 == 0 ? 1 % _path.Length : 0];
                }
                else
                {
                    var roll = hash % 100;
                    cell = roll < 3 ? flowers[hash % flowers.Length] : roll < 24 ? grass[1 % grass.Length] : grass[0];
                }

                Set(_ground, x, y, cell);
            }
        }
    }

    /// <summary>
    /// Trees and rocks. The forest is a closed canopy (the 9-slice, edge pieces chosen by which neighbours are canopy
    /// too) that bulges irregularly towards the valley, fringed by loose round, tall and pine trees with gaps; the ring of
    /// meadow between forest and valley gets lone trees, rocks and bushes; inside the valley only the odd rock or bush,
    /// never where a building or the road will be.
    /// </summary>
    private void BuildDecor()
    {
        var trees = Cells(SpriteKeys.TreeRound).Concat(Cells(SpriteKeys.TreeTall)).Concat(Cells(SpriteKeys.TreePine)).ToArray();
        var canopy = SpriteKeys.Forest.Select(Single).ToArray();
        var rocks = Cells(SpriteKeys.Rock);
        var bush = Single(SpriteKeys.Bush);
        var mushroom = Single(SpriteKeys.Mushroom);
        var sprout = Single(SpriteKeys.Sprout);
        for (var y = -TerrainPlan.BorderY; y < _plan.Height + TerrainPlan.BorderY; y++)
        {
            for (var x = -TerrainPlan.BorderX; x < _plan.Width + TerrainPlan.BorderX; x++)
            {
                if (_plan.IsBusy(x, y))
                {
                    continue;
                }

                var hash = _plan.Hash(x, y);
                var roll = hash % 100;
                var pick = hash / 100;
                Cell? cell;
                if (_plan.IsCanopy(x, y))
                {
                    var row = !_plan.IsCanopy(x, y - 1) ? 0 : !_plan.IsCanopy(x, y + 1) ? 2 : 1;
                    var column = !_plan.IsCanopy(x - 1, y) ? 0 : !_plan.IsCanopy(x + 1, y) ? 2 : 1;
                    cell = canopy[(row * 3) + column];
                }
                else if (_plan.IsForest(x, y))
                {
                    cell = roll < 30 ? (roll < 5 ? mushroom : roll < 10 ? bush : null) : trees[pick % trees.Length];
                }
                else if (_plan.Inside(x, y))
                {
                    cell = roll < 2 ? rocks[pick % rocks.Length] : roll < 4 ? bush : roll < 5 ? sprout : null;
                }
                else
                {
                    cell = roll < 14 ? trees[pick % trees.Length] : roll < 20 ? rocks[pick % rocks.Length] : roll < 25 ? bush : null;
                }

                if (cell is { } c)
                {
                    Set(_decor, x, y, c);
                }
            }
        }

        Set(_decor, _plan.Plaza.X, _plan.Plaza.Y, Single(SpriteKeys.Well));
    }

    private static void Set(TileMapLayer layer, int x, int y, Cell cell) => layer.SetCell(new Vector2I(x, y), cell.Source, cell.Atlas);

    private Cell[] Cells(string family) => _catalog.Family(family).Select(ToCell).ToArray();

    private Cell Single(string key) => ToCell(_catalog.Get(key));

    /// <summary>The tile set cell for a one-tile sprite: one atlas source per sheet, tiles created as they are first used.</summary>
    private Cell ToCell(SpriteSet sprite)
    {
        if (!sprite.IsSingleTile)
        {
            throw new InvalidOperationException("a terrain cell must be a single-tile sprite");
        }

        var piece = sprite.Pieces[0];
        if (!_sources.TryGetValue(piece.Texture, out var source))
        {
            source = new TileSetAtlasSource { Texture = piece.Texture, TextureRegionSize = _tileSet.TileSize };
            _sourceIds[piece.Texture] = _tileSet.AddSource(source);
            _sources[piece.Texture] = source;
        }

        var atlas = new Vector2I((int)(piece.Region.Position.X / _tileSet.TileSize.X), (int)(piece.Region.Position.Y / _tileSet.TileSize.Y));
        if (!source.HasTile(atlas))
        {
            source.CreateTile(atlas);

            // Sort by the tile's foot, not its centre (a tree's trunk is near the bottom of its 16 px).
            source.GetTileData(atlas, 0).YSortOrigin = (_tileSet.TileSize.Y / 2) - 2;
        }

        return new Cell(_sourceIds[piece.Texture], atlas);
    }
}
