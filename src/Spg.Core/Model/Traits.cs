namespace Spg.Core.Model;

/// <summary>
/// Personality on 0–1, rolled at birth and partly inherited. Traits drive rule-breaking, reproduction and how
/// much Divine Power a villager generates. Faith is mutable (worship raises it, erratic laws lower it).
/// </summary>
public sealed class Traits
{
    public double Obedience { get; set; }

    public double Faith { get; set; }

    public double Fertility { get; set; }

    public double Greed { get; set; }
}
