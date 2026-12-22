namespace Spg.Core.Config;

/// <summary>
/// Root of all balance data. Every tunable number in the game is reachable from here, loaded from JSON,
/// so balancing never requires a code change. Use <c>with</c> expressions to tweak values in tests.
/// </summary>
public sealed record GameConfig
{
    public required TimeConfig Time { get; init; }

    public required StartConfig Start { get; init; }

    public required LayoutConfig Layout { get; init; }

    public required NeedsConfig Needs { get; init; }

    public required AgingConfig Aging { get; init; }

    public required DecisionConfig Decision { get; init; }

    public required WorkConfig Work { get; init; }

    public required HousingConfig Housing { get; init; }

    public required ImmigrationConfig Immigration { get; init; }

    public required ReproductionConfig Reproduction { get; init; }

    public required DeathConfig Death { get; init; }

    public required TraitsConfig Traits { get; init; }

    public required LawsConfig Laws { get; init; }

    public required ChaosConfig Chaos { get; init; }

    public required DivinePowerConfig DivinePower { get; init; }


    public required TiesConfig Ties { get; init; }

    public required TargetsConfig Targets { get; init; }

    public required PresentationConfig Presentation { get; init; }

    /// <summary>Demands (prayers and, later, trials and strangers); loaded from demands.json.</summary>
    public DemandsConfig Demands { get; init; } = null!;

    /// <summary>Verdict tuning; loaded from verdict.json.</summary>
    public Judgment.VerdictConfig? Verdict { get; init; }

    /// <summary>Range and consistency problems in this config (empty when valid). See <see cref="ConfigValidator"/>.</summary>
    public IReadOnlyList<string> Validate() => ConfigValidator.Validate(this);

    /// <summary>Name pools; loaded from a separate file, so not part of balance.json.</summary>
    public NamesConfig Names { get; init; } = new() { Female = ["Ada"], Male = ["Bran"], Family = ["Stone"] };
}
