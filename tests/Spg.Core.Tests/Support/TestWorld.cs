using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Model;
using Spg.Core.Randomness;

namespace Spg.Core.Tests.Support;

/// <summary>Builds a small hand-made town for system tests.</summary>
public sealed class TestWorld
{
    public TestWorld(GameConfig? config = null, IRandom? random = null, double food = 100)
    {
        Config = config ?? TestConfig.Default;
        State = new TownState { Food = food };
        Events = new EventBus();
        Ctx = new SimContext(Config, State, random ?? new SeededRandom(1), Events);
        Recorded = new List<IDomainEvent>();
        Events.Subscribe<IDomainEvent>(Recorded.Add);
    }

    public GameConfig Config { get; }

    public TownState State { get; }

    public EventBus Events { get; }

    public SimContext Ctx { get; }

    public List<IDomainEvent> Recorded { get; }

    public House AddHouse()
    {
        var house = new House { Id = State.NextHouseId++, Capacity = Config.Work.HouseCapacity, Tile = new TilePos(State.Houses.Count * 2, 0) };
        State.Houses.Add(house);
        return house;
    }

    public Villager AddVillager(Sex sex = Sex.Female, double ageYears = 25, int? homeId = null, Action<Villager>? setup = null)
    {
        var v = new Villager
        {
            Id = State.NextVillagerId++,
            Name = $"V{State.NextVillagerId}",
            FamilyName = "Test",
            Sex = sex,
            AgeHours = Ctx.Clock.YearsToHours(ageYears),
            Stage = ageYears >= Config.Aging.ElderAgeYears ? LifeStage.Elder : ageYears >= Config.Aging.AdultAgeYears ? LifeStage.Adult : LifeStage.Child,
            HomeId = homeId,
            Needs = new Needs { Hunger = 20, Energy = 80, Happiness = 60 },
            Traits = new Traits { Obedience = 0.5, Faith = 0.5, Fertility = 0.5, Greed = 0.5 },
        };
        setup?.Invoke(v);
        Ctx.AddVillager(v);
        return v;
    }

    public (Villager Woman, Villager Man) AddCouple(int? homeId, double ageYears = 25)
    {
        var w = AddVillager(Sex.Female, ageYears, homeId);
        var m = AddVillager(Sex.Male, ageYears, homeId);
        w.PartnerId = m.Id;
        m.PartnerId = w.Id;
        return (w, m);
    }

    /// <summary>Sets the tick to the given hour of the given day (0-based).</summary>
    public void SetTime(int day, int hour) => State.Tick = (day * Ctx.Clock.TicksPerDay) + (hour / Config.Time.HoursPerTick);

    /// <summary>First day (0-based) that is / is not a Rest Day.</summary>
    public int RestDay(bool rest = true)
    {
        for (var day = 0; day < 1000; day++)
        {
            if (Ctx.Clock.IsRestDay(day * Ctx.Clock.TicksPerDay) == rest)
            {
                return day;
            }
        }

        throw new InvalidOperationException("no such day");
    }

    public void Run(ISimulationSystem system)
    {
        Ctx.BeginTick();
        system.Update(Ctx);
    }

    public IEnumerable<T> EventsOf<T>() => Recorded.OfType<T>();
}
