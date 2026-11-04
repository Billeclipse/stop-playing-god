namespace Spg.Core.Model;

/// <summary>
/// A villager's physical/emotional state, each on 0–100. Note the directions:
/// <see cref="Hunger"/> 0 = full, 100 = starving; <see cref="Energy"/> and <see cref="Happiness"/> 100 = best.
/// Mutable on purpose: needs change every tick and are owned by exactly one villager.
/// </summary>
public sealed class Needs
{
    public double Hunger { get; set; }

    public double Energy { get; set; }

    public double Happiness { get; set; }
}
