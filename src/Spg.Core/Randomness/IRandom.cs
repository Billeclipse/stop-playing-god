namespace Spg.Core.Randomness;

/// <summary>
/// The single source of randomness for a run. Every random decision in Core goes through this
/// interface so that a run is fully reproducible from its seed (and tests can inject fakes).
/// </summary>
public interface IRandom
{
    /// <summary>Returns a double in [0, 1).</summary>
    double NextDouble();

    /// <summary>Returns an int in [0, maxExclusive). <paramref name="maxExclusive"/> must be &gt; 0.</summary>
    int NextInt(int maxExclusive);
}
