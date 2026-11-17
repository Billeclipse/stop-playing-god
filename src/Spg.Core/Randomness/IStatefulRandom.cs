namespace Spg.Core.Randomness;

/// <summary>
/// A random generator whose whole state can be read and written, so a saved run continues with exactly the same
/// random sequence. <see cref="Simulation"/> copies it into <see cref="Model.TownState.RngState"/> after every tick.
/// </summary>
public interface IStatefulRandom : IRandom
{
    ulong State { get; set; }
}
