namespace StopPlayingGod;

/// <summary>
/// Every catalog key the game asks for, in one list, so a missing or misspelt key in <c>godot/art/catalog.json</c>
/// fails loudly at load (and in the SmokeTest) instead of drawing a blank. Families end in ".0", ".1" … (variants).
/// </summary>
public static class SpriteKeys
{
    public const string Grass = "terrain.grass";
    public const string Flowers = "terrain.flowers";
    public const string Path = "terrain.path";
    public const string Well = "terrain.well";
    public const string Bush = "terrain.bush";
    public const string Mushroom = "terrain.mushroom";
    public const string Sprout = "terrain.sprout";
    public const string Water = "water";
    public const string TreeRound = "tree.round";
    public const string TreeTall = "tree.tall";
    public const string TreePine = "tree.pine";
    public const string Rock = "rock";
    public const string SoilTop = "field.soil.top";
    public const string SoilMid = "field.soil.mid";
    public const string SoilBottom = "field.soil.bottom";
    public const string HouseRoof = "house.roof";
    public const string HouseWalls = "house.walls";
    public const string HouseWindowLit = "house.window_lit";
    public const string HouseBurned = "house.burned";
    public const string Temple = "temple";
    public const string Stockpile = "stockpile";
    public const string Man = "villager.man";
    public const string Woman = "villager.woman";
    public const string ElderMan = "villager.elder_man";
    public const string ElderWoman = "villager.elder_woman";
    public const string PropGather = "villager.prop.gather";
    public const string PropBuild = "villager.prop.build";
    public const string PropEat = "villager.prop.eat";

    /// <summary>Tint keys (colours multiplied onto sprites).</summary>
    public const string RoofTint = "house.roof";
    public const string CrowdedTint = "house.crowded";
    public const string BurningTint = "house.burning";
    public const string BurnedTint = "house.burned";
    public const string HairTint = "villager.hair";
    public const string ClothesTint = "villager.clothes";
    public const string SelectedTint = "villager.selected";
    public const string HoverTint = "villager.hover";
    public const string LawBreakTint = "villager.lawbreak";

    /// <summary>Crop families by Core's season index (0 spring … 3 winter): sprout, growing, ripe, withered.</summary>
    public static readonly IReadOnlyList<string> CropBySeason = ["crop.spring", "crop.summer", "crop.autumn", "crop.winter"];

    /// <summary>Building site by stage 1–3 (from the site's progress).</summary>
    public static readonly IReadOnlyList<string> HouseSite = ["house.site.1", "house.site.2", "house.site.3"];

    /// <summary>The paved plaza's 3 × 3 pieces, row by row from the north-west.</summary>
    public static readonly IReadOnlyList<string> Plaza =
        ["terrain.plaza.nw", "terrain.plaza.n", "terrain.plaza.ne", "terrain.plaza.w", "terrain.plaza.c", "terrain.plaza.e", "terrain.plaza.sw", "terrain.plaza.s", "terrain.plaza.se"];

    /// <summary>The forest canopy's 3 × 3 edge pieces (a 9-slice), row by row from the north-west.</summary>
    public static readonly IReadOnlyList<string> Forest =
        ["forest.nw", "forest.n", "forest.ne", "forest.w", "forest.c", "forest.e", "forest.sw", "forest.s", "forest.se"];

    /// <summary>Plain keys that must exist.</summary>
    public static IEnumerable<string> Singles =>
        Plaza.Concat(Forest).Concat(HouseSite).Concat([Well, Bush, Mushroom, Sprout, HouseRoof, HouseWalls, HouseWindowLit, HouseBurned, Temple, PropGather, PropBuild, PropEat]);

    /// <summary>Families that must have at least a ".0" entry.</summary>
    public static IEnumerable<string> Families =>
        CropBySeason.Concat([Grass, Flowers, Path, Water, TreeRound, TreeTall, TreePine, Rock, SoilTop, SoilMid, SoilBottom, Stockpile, Man, Woman, ElderMan, ElderWoman]);

    /// <summary>Families drawn as <c>TileMapLayer</c> cells: every entry must be exactly one tile.</summary>
    public static IEnumerable<string> TileFamilies =>
        CropBySeason.Concat([Grass, Flowers, Path, Water, TreeRound, TreeTall, TreePine, Rock, SoilTop, SoilMid, SoilBottom]);

    /// <summary>Tints that must exist.</summary>
    public static IEnumerable<string> Tints => [RoofTint, CrowdedTint, BurningTint, BurnedTint, HairTint, ClothesTint, SelectedTint, HoverTint, LawBreakTint];

    /// <summary>Villager bodies: one tile each (the palette shader finds hair and clothes by the row inside the tile).</summary>
    public static IEnumerable<string> Bodies => [Man, Woman, ElderMan, ElderWoman];
}
