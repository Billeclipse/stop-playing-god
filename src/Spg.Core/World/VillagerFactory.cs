using Spg.Core.Config;
using Spg.Core.Model;
using Spg.Core.Randomness;

namespace Spg.Core.World;

/// <summary>
/// The only place villagers are created – the First Two and every newborn – so names, ids and trait
/// inheritance rules are consistent.
/// </summary>
public sealed class VillagerFactory
{
    private readonly GameConfig _config;
    private readonly IRandom _random;

    /// <summary>Creates a factory bound to a run's config and random generator.</summary>
    public VillagerFactory(GameConfig config, IRandom random)
    {
        _config = config;
        _random = random;
    }

    /// <summary>Creates one of the First Two: an adult with fully random traits.</summary>
    public Villager CreateFounder(TownState state, Sex sex, long ageHours, int homeId, TilePos tile)
    {
        var villager = NewVillager(state, sex, _random.Pick(_config.Names.Family));
        villager.AgeHours = ageHours;
        villager.Stage = LifeStage.Adult;
        villager.HomeId = homeId;
        villager.Tile = tile;
        villager.Needs = new Needs
        {
            Hunger = _config.Start.Hunger,
            Energy = _config.Start.Energy,
            Happiness = _config.Start.Happiness,
        };
        villager.Traits = RandomTraits();
        return villager;
    }

    /// <summary>Creates a newborn whose traits blend the parents' with some randomness.</summary>
    public Villager CreateChild(TownState state, Villager mother, Villager father)
    {
        var sex = _random.Chance(0.5) ? Sex.Female : Sex.Male;
        var child = NewVillager(state, sex, father.FamilyName);
        child.Stage = LifeStage.Child;
        child.MotherId = mother.Id;
        child.FatherId = father.Id;
        child.HomeId = mother.HomeId;
        child.Tile = mother.Tile;
        child.Needs = new Needs
        {
            Hunger = 0,
            Energy = _config.Start.Energy,
            Happiness = (mother.Needs.Happiness + father.Needs.Happiness) / 2,
        };
        child.Traits = new Traits
        {
            Obedience = Inherit(mother.Traits.Obedience, father.Traits.Obedience),
            Faith = Inherit(mother.Traits.Faith, father.Traits.Faith),
            Fertility = Inherit(mother.Traits.Fertility, father.Traits.Fertility),
            Greed = Inherit(mother.Traits.Greed, father.Traits.Greed),
        };
        return child;
    }

    private Villager NewVillager(TownState state, Sex sex, string familyName)
    {
        var pool = sex == Sex.Female ? _config.Names.Female : _config.Names.Male;
        return new Villager
        {
            Id = state.NextVillagerId++,
            Name = _random.Pick(pool),
            FamilyName = familyName,
            Sex = sex,
            Activity = Activity.Idle,
        };
    }

    private Traits RandomTraits() => new()
    {
        Obedience = _random.NextDouble(),
        Faith = _random.NextDouble(),
        Fertility = _random.NextDouble(),
        Greed = _random.NextDouble(),
    };

    private double Inherit(double a, double b)
    {
        var w = _config.Traits.InheritanceWeight;
        var inherited = (a + b) / 2;
        var value = (w * inherited) + ((1 - w) * _random.NextDouble());
        value += _random.Range(-_config.Traits.MutationSpread, _config.Traits.MutationSpread);
        return Math.Clamp(value, 0, 1);
    }
}
