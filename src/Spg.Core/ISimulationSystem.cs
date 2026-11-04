namespace Spg.Core;

/// <summary>
/// One slice of game rules (needs, aging, reproduction, …). Systems run in a fixed order each tick.
/// Adding a feature means adding a system, not growing a god class.
/// </summary>
public interface ISimulationSystem
{
    /// <summary>Applies this system's rules for the current tick.</summary>
    void Update(SimContext ctx);
}
