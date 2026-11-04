namespace Spg.Core.Randomness;

/// <summary>
/// Deterministic SplitMix64 generator. Chosen over <see cref="System.Random"/> because its algorithm is
/// fixed forever (System.Random's is an implementation detail) and its whole state is one <see cref="ulong"/>,
/// which makes saving/restoring a run trivial.
/// </summary>
public sealed class SeededRandom : IStatefulRandom
{
    /// <summary>Creates a generator for the given run seed.</summary>
    public SeededRandom(long seed)
    {
        State = unchecked((ulong)seed) ^ 0x5DEECE66DUL;
    }

    /// <summary>Full internal state. Persist it to resume the exact same random sequence.</summary>
    public ulong State { get; set; }

    /// <inheritdoc />
    public double NextDouble() => (NextUInt64() >> 11) * (1.0 / (1UL << 53));

    /// <inheritdoc />
    public int NextInt(int maxExclusive)
    {
        if (maxExclusive <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), "Must be positive.");
        }

        return (int)(NextUInt64() % (ulong)maxExclusive);
    }

    private ulong NextUInt64()
    {
        unchecked
        {
            State += 0x9E3779B97F4A7C15UL;
            var z = State;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }
    }
}
