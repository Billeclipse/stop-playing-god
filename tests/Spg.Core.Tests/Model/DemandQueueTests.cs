using Spg.Core.Model;
using Spg.Core.Serialization;

namespace Spg.Core.Tests.Model;

/// <summary>The demand queue keeps every open demand in arrival order, hands out ids once, and survives a save.</summary>
public sealed class DemandQueueTests
{
    private static Petition Prayer(DemandQueue queue, int villager) =>
        new() { Id = queue.TakeId(), VillagerId = villager, Kind = PetitionKind.Food, Title = $"V{villager} prays" };

    [Fact]
    public void Ids_AreHandedOutOnce_InOrder()
    {
        var queue = new DemandQueue();
        Assert.Equal(1, queue.TakeId());
        Assert.Equal(2, queue.TakeId());
        Assert.Equal(3, queue.NextId);
    }

    [Fact]
    public void Front_IsTheOldestOpenDemand_AndNullWhenEmpty()
    {
        var queue = new DemandQueue();
        Assert.Null(queue.Front);
        var first = Prayer(queue, 1);
        var second = Prayer(queue, 2);
        queue.Add(first);
        queue.Add(second);
        Assert.Same(first, queue.Front);

        Assert.True(queue.Remove(first));
        Assert.Same(second, queue.Front);
        Assert.False(queue.Remove(first));
        Assert.Equal(1, queue.Count);
    }

    [Fact]
    public void Find_All_Any_SeeOnlyOpenDemandsOfTheAskedKind()
    {
        var queue = new DemandQueue();
        var a = Prayer(queue, 1);
        var b = Prayer(queue, 2);
        queue.Add(a);
        queue.Add(b);

        Assert.Same(b, queue.Find<Petition>(b.Id));
        Assert.Null(queue.Find<Petition>(99));
        Assert.Equal([a, b], queue.All<Petition>());
        Assert.True(queue.Any<Petition>(p => p.VillagerId == 2));
        Assert.False(queue.Any<Petition>(p => p.VillagerId == 3));
    }

    [Fact]
    public void TakeAll_EmptiesTheQueueOfThatKind_InOrder()
    {
        var queue = new DemandQueue();
        var a = Prayer(queue, 1);
        var b = Prayer(queue, 2);
        queue.Add(a);
        queue.Add(b);

        Assert.Equal([a, b], queue.TakeAll<Petition>());
        Assert.Equal(0, queue.Count);
        Assert.Empty(queue.TakeAll<Petition>());
        Assert.Equal(3, queue.NextId);
    }

    [Fact]
    public void OpenDemands_RoundTripThroughTheStateJson_WithTheirKind()
    {
        var state = new TownState();
        var prayer = Prayer(state.Demands, 7);
        prayer.Law = new LawId("NoStealing");
        prayer.Deserved = true;
        prayer.Detail = "Hunger 80 of 100.";
        prayer.HomeResidents = 7;
        prayer.HomeCapacity = 5;
        prayer.BrokeLawLately = true;
        state.Demands.Add(prayer);

        var json = TownStateSerializer.Serialize(state);
        Assert.Contains("\"$demand\":\"prayer\"", json);
        var back = TownStateSerializer.Deserialize(json);

        var restored = Assert.IsType<Petition>(Assert.Single(back.Demands.Open));
        Assert.Equal(prayer.Id, restored.Id);
        Assert.Equal(7, restored.VillagerId);
        Assert.Equal(prayer.Law, restored.Law);
        Assert.True(restored.Deserved);
        Assert.Equal(prayer.Detail, restored.Detail);
        Assert.Equal(prayer.HomeResidents, restored.HomeResidents);
        Assert.Equal(prayer.HomeCapacity, restored.HomeCapacity);
        Assert.Equal(prayer.BrokeLawLately, restored.BrokeLawLately);
        Assert.Equal(state.Demands.NextId, back.Demands.NextId);
        Assert.Equal(json, TownStateSerializer.Serialize(back));
    }
}
