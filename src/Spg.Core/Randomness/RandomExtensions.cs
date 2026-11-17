namespace Spg.Core.Randomness;

/// <summary>
/// Convenience helpers on <see cref="IRandom"/> so systems read like rules ("Chance(0.1)")
/// instead of arithmetic, while every draw still flows through the run's single generator.
/// </summary>
public static class RandomExtensions
{
    /// <summary>True with probability <paramref name="probability"/> (clamped to [0,1]).</summary>
    public static bool Chance(this IRandom random, double probability)
    {
        if (probability <= 0)
        {
            return false;
        }

        if (probability >= 1)
        {
            return true;
        }

        return random.NextDouble() < probability;
    }

    /// <summary>Uniform double in [min, max).</summary>
    public static double Range(this IRandom random, double min, double max) => min + (random.NextDouble() * (max - min));

    /// <summary>Uniform int in [min, maxInclusive].</summary>
    public static int RangeInclusive(this IRandom random, int min, int maxInclusive) => min + random.NextInt(maxInclusive - min + 1);

    /// <summary>Picks one element uniformly. The list must not be empty.</summary>
    public static T Pick<T>(this IRandom random, IReadOnlyList<T> items) => items[random.NextInt(items.Count)];

    /// <summary>Deterministic in-place Fisher–Yates shuffle.</summary>
    public static void Shuffle<T>(this IRandom random, IList<T> items)
    {
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = random.NextInt(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }
    }
}
