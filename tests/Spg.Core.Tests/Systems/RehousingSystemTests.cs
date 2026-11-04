using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

public sealed class RehousingSystemTests
{
    private static int Residents(TestWorld w, House house) => w.State.Villagers.Count(v => v.HomeId == house.Id);

    private static void AddPeople(TestWorld w, House house, int count, double ageYears = 30)
    {
        for (var i = 0; i < count; i++)
        {
            w.AddVillager(ageYears: ageYears, homeId: house.Id, setup: x => x.MotherId = 900 + house.Id);
        }
    }

    [Fact]
    public void CrowdedHouse_Splits_TheYoungFamilyMovesTogether()
    {
        var w = new TestWorld();
        var crowded = w.AddHouse();
        var (oldMother, oldFather) = w.AddCouple(crowded.Id, ageYears: 45);
        var son = w.AddVillager(Sex.Male, ageYears: 16, homeId: crowded.Id, setup: x => x.MotherId = oldMother.Id);
        var (youngMother, youngFather) = w.AddCouple(crowded.Id, ageYears: 20);
        var baby = w.AddVillager(ageYears: 1, homeId: crowded.Id, setup: x => x.MotherId = youngMother.Id);
        w.AddVillager(ageYears: 2, homeId: crowded.Id, setup: x => x.FatherId = youngFather.Id);
        var other = w.AddHouse();
        AddPeople(w, other, 1);
        Assert.Equal(7, Residents(w, crowded));

        w.SetTime(1, 0);
        w.Run(new RehousingSystem());

        Assert.Equal(other.Id, youngMother.HomeId);
        Assert.Equal(other.Id, youngFather.HomeId);
        Assert.Equal(other.Id, baby.HomeId);
        Assert.All(new[] { oldMother, oldFather, son }, v => Assert.Equal(crowded.Id, v.HomeId));
        Assert.Equal(3, Residents(w, crowded));
        Assert.Equal(5, Residents(w, other));
        Assert.Equal(0, w.State.HousingShortage);
    }

    [Fact]
    public void Teens_MoveOutAlone_WhileYoungChildrenStayWithTheirParents()
    {
        var w = new TestWorld();
        var crowded = w.AddHouse();
        var (mother, _) = w.AddCouple(crowded.Id, ageYears: 40);
        var little = Enumerable.Range(0, 3)
            .Select(_ => w.AddVillager(ageYears: 4, homeId: crowded.Id, setup: x => x.MotherId = mother.Id))
            .ToList();
        var son = w.AddVillager(Sex.Male, ageYears: 15, homeId: crowded.Id, setup: x => x.MotherId = mother.Id);
        var daughter = w.AddVillager(ageYears: 16, homeId: crowded.Id, setup: x => x.MotherId = mother.Id);
        var a = w.AddHouse();
        AddPeople(w, a, 4);
        var b = w.AddHouse();
        AddPeople(w, b, 4);

        w.SetTime(1, 0);
        w.Run(new RehousingSystem());

        Assert.Equal(a.Id, son.HomeId);
        Assert.Equal(b.Id, daughter.HomeId);
        Assert.All(little, c => Assert.Equal(crowded.Id, c.HomeId));
        Assert.Equal(5, Residents(w, crowded));
    }

    [Fact]
    public void NobodyMovesIntoAFullHouse()
    {
        var w = new TestWorld();
        var crowded = w.AddHouse();
        var (mother, _) = w.AddCouple(crowded.Id, ageYears: 40);
        var son = w.AddVillager(Sex.Male, ageYears: 15, homeId: crowded.Id, setup: x => x.MotherId = mother.Id);
        for (var i = 0; i < 4; i++)
        {
            w.AddVillager(ageYears: 3, homeId: crowded.Id, setup: x => x.MotherId = mother.Id);
        }

        var full = w.AddHouse();
        AddPeople(w, full, full.Capacity);

        w.SetTime(1, 0);
        w.Run(new RehousingSystem());

        Assert.Equal(crowded.Id, son.HomeId);
        Assert.Equal(7, Residents(w, crowded));
        Assert.Equal(full.Capacity, Residents(w, full));
        Assert.Equal(2, w.State.HousingShortage);
    }

    [Fact]
    public void AFamilyTooBigForAnyHouse_SendsItsOldestChildrenNextDoor()
    {
        var w = new TestWorld();
        var home = w.AddHouse();
        var (mother, _) = w.AddCouple(home.Id, ageYears: 35);
        var kids = Enumerable.Range(0, 6)
            .Select(i => w.AddVillager(ageYears: 1 + i, homeId: home.Id, setup: x => x.MotherId = mother.Id))
            .ToList();
        var fresh = w.AddHouse();

        w.SetTime(1, 0);
        w.Run(new RehousingSystem());

        Assert.Equal(home.Capacity, Residents(w, home));
        Assert.Equal(fresh.Id, kids[5].HomeId);
        Assert.Equal(fresh.Id, kids[4].HomeId);
        Assert.Equal(fresh.Id, kids[3].HomeId);
        Assert.Equal(mother.HomeId, home.Id);
        Assert.Equal(0, w.State.HousingShortage);
    }

    [Fact]
    public void OvercrowdingIsRelieved_OnlyAtTheStartOfADay()
    {
        var w = new TestWorld();
        var crowded = w.AddHouse();
        w.AddCouple(crowded.Id, ageYears: 40);
        AddPeople(w, crowded, 4, ageYears: 18);
        var spare = w.AddHouse();
        AddPeople(w, spare, 1);

        w.SetTime(1, 5);
        w.Run(new RehousingSystem());
        Assert.Equal(6, Residents(w, crowded));

        w.SetTime(2, 0);
        w.Run(new RehousingSystem());
        Assert.Equal(5, Residents(w, crowded));
    }

    [Fact]
    public void EmptyHouse_GetsTheYoungestCouple_WithTheirChildren()
    {
        var w = new TestWorld();
        var old = w.AddHouse();
        var (oldMother, _) = w.AddCouple(old.Id, ageYears: 45);
        var (youngMother, youngFather) = w.AddCouple(old.Id, ageYears: 20);
        var child = w.AddVillager(ageYears: 1, homeId: old.Id, setup: x => x.MotherId = youngMother.Id);
        var fresh = w.AddHouse();
        w.SetTime(1, 0);
        w.Run(new RehousingSystem());
        Assert.Equal(fresh.Id, youngMother.HomeId);
        Assert.Equal(fresh.Id, youngFather.HomeId);
        Assert.Equal(fresh.Id, child.HomeId);
        Assert.Equal(old.Id, oldMother.HomeId);
    }

    [Fact]
    public void TheOnlyFamily_DoesNotMoveIntoAnEmptyHouse()
    {
        var w = new TestWorld();
        var home = w.AddHouse();
        var (mother, _) = w.AddCouple(home.Id, ageYears: 30);
        w.AddVillager(ageYears: 2, homeId: home.Id, setup: x => x.MotherId = mother.Id);
        var fresh = w.AddHouse();
        w.SetTime(1, 0);
        w.Run(new RehousingSystem());
        Assert.Equal(3, Residents(w, home));
        Assert.Equal(0, Residents(w, fresh));
    }

    [Fact]
    public void Homeless_AreHoused()
    {
        var w = new TestWorld();
        var house = w.AddHouse();
        var v = w.AddVillager(homeId: 404);
        w.SetTime(0, 5);
        w.Run(new RehousingSystem());
        Assert.Equal(house.Id, v.HomeId);
    }

    [Fact]
    public void Homeless_StillGetARoof_WhenEveryHouseIsFull()
    {
        var w = new TestWorld();
        var house = w.AddHouse();
        AddPeople(w, house, house.Capacity);
        var v = w.AddVillager(homeId: null);
        w.SetTime(0, 5);
        w.Run(new RehousingSystem());
        Assert.Equal(house.Id, v.HomeId);
    }
}
