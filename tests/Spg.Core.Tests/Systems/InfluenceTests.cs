using Spg.Core.Model;
using Spg.Core.Systems;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Systems;

/// <summary>How the town shapes people (design-v0.3 §B5 #6–8): friends' influence, parents' upbringing, shared meals.</summary>
public sealed class InfluenceTests
{
    private readonly TestWorld _w = new(random: new FixedRandom(0));

    private void Befriend(Villager a, Villager b)
    {
        a.Ties.Add(new Tie(b.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
        b.Ties.Add(new Tie(a.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
    }

    [Fact]
    public void AVillager_ClosesTheConfiguredShareOfTheGap_InTheConfiguredYears()
    {
        var cfg = _w.Config.Ties.Influence;
        var v = _w.AddVillager(setup: x => x.Traits = new Traits { Obedience = 0.2, Faith = 0.9, Greed = 0.5, Fertility = 0.3 });
        foreach (var (obedience, faith) in new[] { (0.6, 0.1), (1.0, 0.3) })
        {
            // One-sided ties hold the friends still, so the rate can be read off.
            var friend = _w.AddVillager(setup: x => x.Traits = new Traits { Obedience = obedience, Faith = faith, Greed = 0.5, Fertility = 1 });
            v.Ties.Add(new Tie(friend.Id, TieKind.Friend, 1, 0, TieCause.Plaza));
        }

        var foe = _w.AddVillager(setup: x => x.Traits.Obedience = 0);
        v.Ties.Add(new Tie(foe.Id, TieKind.Grudge, 1, 0, TieCause.Fight));
        var system = new InfluenceSystem();
        for (var day = 0; day < cfg.Years * _w.Config.Time.DaysPerYear; day++)
        {
            _w.SetTime(day, 0);
            _w.Run(system);
            _w.SetTime(day, 12);
            _w.Run(system); // once a day only
        }

        Assert.Equal(0.2 + ((0.8 - 0.2) * cfg.GapShare), v.Traits.Obedience, 9);
        Assert.Equal(0.9 + ((0.2 - 0.9) * cfg.GapShare), v.Traits.Faith, 9);
        Assert.Equal((0.5, 0.3), (v.Traits.Greed, v.Traits.Fertility));
    }

    [Fact]
    public void TwoFriends_MeetInTheMiddle_WhoeverComesFirst()
    {
        var a = _w.AddVillager(setup: x => x.Traits.Greed = 0.1);
        var b = _w.AddVillager(setup: x => x.Traits.Greed = 0.9);
        Befriend(a, b);
        _w.Run(new InfluenceSystem());
        Assert.True(a.Traits.Greed > 0.1);
        Assert.Equal(1, a.Traits.Greed + b.Traits.Greed, 9);
    }

    [Fact]
    public void GrowingUp_MovesObedienceFaithAndGreed_TowardTheLivingParents()
    {
        var share = _w.Config.Traits.UpbringingShare;
        var (mother, father) = _w.AddCouple(null);
        mother.Traits = new Traits { Obedience = 0.8, Faith = 0.2, Greed = 0.6, Fertility = 1 };
        father.Traits = new Traits { Obedience = 0.6, Faith = 0.4, Greed = 0.8, Fertility = 1 };
        father.LawsBroken = 2;
        Villager Child(int? motherId, int? fatherId) => _w.AddVillager(ageYears: 5, setup: v =>
        {
            v.AgeHours = _w.Ctx.Clock.YearsToHours(_w.Config.Aging.AdultAgeYears);
            (v.MotherId, v.FatherId) = (motherId, fatherId);
        });
        var both = Child(mother.Id, father.Id);
        var half = Child(mother.Id, 999); // the father is dead
        var orphan = Child(998, 999);
        _w.Run(new AgingSystem());

        Assert.Equal(0.5 + ((0.7 - 0.5) * share), both.Traits.Obedience, 9);
        Assert.Equal(0.5 + ((0.3 - 0.5) * share), both.Traits.Faith, 9);
        Assert.Equal(0.5 + ((0.7 - 0.5) * share), both.Traits.Greed, 9);
        Assert.Equal(0.5, both.Traits.Fertility);
        Assert.Equal([new Upbringer(mother.FullName, false), new Upbringer(father.FullName, true)], both.RaisedBy);
        Assert.Equal(0.5 + ((0.8 - 0.5) * share), half.Traits.Obedience, 9);
        Assert.Equal((0.5, 0), (orphan.Traits.Obedience, orphan.RaisedBy.Count));

        _w.Run(new AgingSystem()); // once in a life
        Assert.Equal(2, both.RaisedBy.Count);
    }
}
