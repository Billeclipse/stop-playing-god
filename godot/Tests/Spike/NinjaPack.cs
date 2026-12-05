using Godot;
using Spg.Core.Model;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// Pixel-boy's Ninja Adventure (the fallback, design-v0.3 §A3) mapped to the same game things, for the two comparison
/// shots. Fields have no crops (colour patches by season), buildings are 3 × 3 tiles and wider, so it is drawn as-is.
/// </summary>
public sealed class NinjaPack : SpikePack
{
    private static readonly string[] Men = ["Villager", "Villager2", "Villager3", "Hunter"];
    private static readonly string[] Women = ["Woman", "Villager4", "Princess", "Cavegirl"];
    private static readonly string[] OldMen = ["OldMan", "OldMan2", "OldMan3"];
    private static readonly string[] Children = ["Child", "Boy", "EggGirl"];
    private static readonly Vector2I[] Stock = [new(0, 0), new(1, 0), new(0, 1), new(4, 0), new(1, 1), new(5, 0)];

    private readonly Texture2D _floor = Load("res://assets/ninja-adventure/TilesetFloor.png");
    private readonly Texture2D _nature = Load("res://assets/ninja-adventure/TilesetNature.png");
    private readonly Texture2D _field = Load("res://assets/ninja-adventure/TilesetField.png");
    private readonly Texture2D _water = Load("res://assets/ninja-adventure/TilesetWater.png");
    private readonly Texture2D _house = Load("res://assets/ninja-adventure/TilesetHouse.png");
    private readonly Texture2D _element = Load("res://assets/ninja-adventure/TilesetElement.png");
    private readonly Dictionary<string, Texture2D> _people = new();
    private readonly Dictionary<SpikeEmote, Texture2D> _emotes = new();

    public NinjaPack()
    {
        foreach (var name in Men.Concat(Women).Concat(OldMen).Concat(Children).Append("OldWoman"))
        {
            _people[name] = Load($"res://assets/ninja-adventure/characters/{name}.png");
        }

        foreach (var (kind, n) in new[]
                 {
                     (SpikeEmote.Heart, 27), (SpikeEmote.Anger, 9), (SpikeEmote.Alert, 22), (SpikeEmote.Question, 25),
                     (SpikeEmote.Sleep, 28), (SpikeEmote.Sad, 16),
                 })
        {
            _emotes[kind] = Load($"res://assets/ninja-adventure/emotes/emote{n}.png");
        }

        House = SpikeComposite.Single(At(_house, 0, 7, 3, 3));
        Temple = SpikeComposite.Single(At(_house, 12, 0, 4, 3));
    }

    public override string Name => "Ninja Adventure (Pixel-boy)";

    public override SpikeComposite House { get; }

    public override SpikeComposite Ruin => House;

    public override Color RuinTint => new(0.3f, 0.27f, 0.25f);

    public override SpikeComposite Temple { get; }

    public override bool TintPeople => false;

    public override SpikeSprite PlazaCentre => At(_element, 3, 0);

    public override SpikeSprite Grass(int hash) => (hash % 100) switch
    {
        < 10 => At(_floor, 3, 11),
        < 25 => At(_floor, 4, 12),
        _ => At(_floor, 0, 12),
    };

    public override SpikeSprite Path(int hash) => At(_floor, 12, 8);

    public override SpikeSprite Water(int hash) => hash % 5 == 0 ? At(_water, 11, 2) : At(_water, 1, 1);

    public override SpikeSprite? Forest(bool north, bool east, bool south, bool west) => null;

    public override SpikeSprite Tree(int variant) => (variant % 3) switch
    {
        0 => At(_nature, 0, 0, 2, 2),
        1 => At(_nature, 2, 0, 2, 2),
        _ => At(_nature, 6, 0, 2, 2),
    };

    public override SpikeSprite Rock(int variant) => At(_nature, 17 + (variant % 2), 9);

    public override SpikeSprite Plaza(int dx, int dy) => At(_floor, 11, 19);

    public override SpikeSprite FieldGround(int column, int row, int season) => season switch
    {
        0 => At(_field, 1, 7),
        1 => At(_field, 1, 4),
        2 => At(_field, 1, 1),
        _ => At(_field, 1, 13),
    };

    public override SpikeSprite? Crop(int column, int season) => null;

    public override SpikeComposite Construction(int stage) => House;

    public override SpikeSprite StockpilePiece(int index) => At(_element, Stock[index % Stock.Length].X, Stock[index % Stock.Length].Y);

    public override SpikeSprite Person(LifeStage stage, Sex sex, int id)
    {
        var name = (stage, sex) switch
        {
            (LifeStage.Child, _) => Children[id % Children.Length],
            (LifeStage.Elder, Sex.Female) => "OldWoman",
            (LifeStage.Elder, _) => OldMen[id % OldMen.Length],
            (_, Sex.Female) => Women[id % Women.Length],
            _ => Men[id % Men.Length],
        };
        return new SpikeSprite(_people[name], new Rect2(0, 0, Tile, Tile));
    }

    public override SpikeSprite? Emote(SpikeEmote kind) => _emotes.TryGetValue(kind, out var t) ? Whole(t) : null;
}
