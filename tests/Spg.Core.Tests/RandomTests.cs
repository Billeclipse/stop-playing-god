using Spg.Core.Randomness;

namespace Spg.Core.Tests;

public sealed class RandomTests
{
    [Fact]
    public void SameSeed_GivesSameSequence()
    {
        var a = new SeededRandom(123);
        var b = new SeededRandom(123);
        for (var i = 0; i < 1000; i++)
        {
            Assert.Equal(a.NextDouble(), b.NextDouble());
        }
    }

    [Fact]
    public void DifferentSeeds_Differ()
    {
        Assert.NotEqual(new SeededRandom(1).NextDouble(), new SeededRandom(2).NextDouble());
    }

    [Fact]
    public void Values_StayInRange()
    {
        var r = new SeededRandom(7);
        for (var i = 0; i < 10_000; i++)
        {
            var d = r.NextDouble();
            Assert.InRange(d, 0, 0.9999999999);
            Assert.InRange(r.NextInt(5), 0, 4);
        }
    }

    [Fact]
    public void NextInt_RejectsNonPositive()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new SeededRandom(1).NextInt(0));
    }

    [Fact]
    public void State_CanBeRestored()
    {
        var r = new SeededRandom(5);
        r.NextDouble();
        var saved = r.State;
        var expected = r.NextDouble();
        var restored = new SeededRandom(0) { State = saved };
        Assert.Equal(expected, restored.NextDouble());
    }

    [Fact]
    public void Chance_EdgeProbabilities()
    {
        var r = new SeededRandom(3);
        Assert.False(r.Chance(0));
        Assert.True(r.Chance(1));
    }
}
