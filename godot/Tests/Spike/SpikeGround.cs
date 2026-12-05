using Godot;
using Spg.Core;

namespace StopPlayingGod.Tests.Spike;

/// <summary>
/// The flat layer under everything: grass variants by tile hash, the river, the forest 9-slice, the road and
/// doorsteps, the paved plaza and the two field bands with this season's crops. Drawn once (static scene); in G1 this
/// becomes a <c>TileMapLayer</c> built from <c>Layout</c>.
/// </summary>
public sealed partial class SpikeGround : Node2D
{
    private const int T = SpikePack.Tile;

    public SpikePack Pack { get; set; } = null!;

    public SpikeTerrain Terrain { get; set; } = null!;

    public Simulation Sim { get; set; } = null!;

    public override void _Draw()
    {
        var b = SpikeTerrain.Border;
        var season = Sim.Clock.SeasonIndex(Sim.State.Tick);
        for (var y = -b; y < Terrain.Height + b; y++)
        {
            for (var x = -b; x < Terrain.Width + b; x++)
            {
                DrawTile(x, y, season);
            }
        }

        foreach (var house in Sim.State.Houses)
        {
            // The door is the right-hand wall tile of the 2 × 2 house centred on its plot: a doorstep below it.
            Put(Pack.Path(house.Id), new Vector2((house.Tile.X + 0.5f) * T, (house.Tile.Y + 1.5f) * T));
        }
    }

    private void DrawTile(int x, int y, int season)
    {
        var at = new Vector2(x * T, y * T);
        var hash = Terrain.Hash(x, y);
        if (Terrain.IsRiver(x, y))
        {
            Put(Pack.Water(hash), at);
            return;
        }

        Put(Pack.Grass(hash), at);
        if (Terrain.IsForest(x, y) && Pack.Forest(
                Terrain.IsForest(x, y - 1), Terrain.IsForest(x + 1, y), Terrain.IsForest(x, y + 1), Terrain.IsForest(x - 1, y)) is { } forest)
        {
            Put(forest, at);
        }
        else if (Terrain.IsField(x, y))
        {
            var row = y == 0 ? 0 : y == Terrain.Height - 1 ? 2 : 1;
            Put(Pack.FieldGround(x, row, season), at);
            if (Pack.Crop(x, season) is { } crop)
            {
                Put(crop, at);
            }
        }
        else if (Terrain.IsPlaza(x, y))
        {
            Put(Pack.Plaza(x - Terrain.Plaza.X, y - Terrain.Plaza.Y), at);
            if (x == Terrain.Plaza.X && y == Terrain.Plaza.Y)
            {
                Put(Pack.PlazaCentre, at);
            }
        }
        else if (Terrain.IsPath(x, y))
        {
            Put(Pack.Path(hash), at);
        }
    }

    private void Put(SpikeSprite sprite, Vector2 at) => DrawTextureRectRegion(sprite.Texture, new Rect2(at, sprite.Size), sprite.Region);
}
