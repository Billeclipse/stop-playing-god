namespace Spg.Core.Model;

/// <summary>
/// The single house currently being built. Builders pour work-hours into it until it becomes a <see cref="House"/>.
/// One site at a time keeps building slower than breeding (pillar: order is linear, growth exponential).
/// </summary>
public sealed class ConstructionSite
{
    public TilePos Tile { get; set; }

    public double Progress { get; set; }
}
