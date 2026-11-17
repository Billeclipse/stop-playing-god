using Spg.Core.Randomness;

namespace Spg.Core.Tests.Support;

/// <summary>An IRandom that always returns the same value: 0 makes every Chance succeed, 0.9999 makes it fail.</summary>
public sealed class FixedRandom(double value) : IRandom
{
    public double NextDouble() => value;

    public int NextInt(int maxExclusive) => Math.Min(maxExclusive - 1, (int)(value * maxExclusive));
}
