namespace Spg.Core.Model;

/// <summary>
/// Strangers at the gate who ask to settle (docs/design-v0.2.md §2.3 #3). They concern the whole town, so there is no
/// subject to find; the deciding facts – plots left, food a head – are on the HUD. Plain data;
/// <see cref="Spg.Core.Demands.StrangersKind"/> owns the rules.
/// </summary>
public sealed class Strangers : Demand
{
    /// <summary>Id of the strangers kind among demands.</summary>
    public const string KindName = "strangers";

    public const string WelcomeOption = "welcome";

    public const string TurnAwayOption = "turnAway";

    /// <summary>The default: the town decides by its own temperament.</summary>
    public const string TownOption = "town";

    /// <summary>How many ask to settle.</summary>
    public int Count { get; set; }

    /// <inheritdoc />
    public override string KindId => KindName;

    /// <inheritdoc />
    public override int? SubjectId => null;
}
