namespace Spg.Core.Model;

/// <summary>
/// An open trial: a villager broke an active law again and the town – or someone with a grudge, who may be lying (v0.3) –
/// brings them before its god (docs/design-v0.2.md §2.3 #2). The case is fixed when the card opens (D129): everything the
/// inspector shows about it and the ruling is judged on stands here as it was then, whatever the accused does while they
/// wait – also for a false charge, so that only the facts give it away. Plain data; <see cref="Spg.Core.Demands.TrialKind"/> owns the rules.
/// </summary>
public sealed class Trial : Demand
{
    /// <summary>Id of the trial kind among demands.</summary>
    public const string KindName = "trial";

    public const string PunishOption = "punish";

    public const string PardonOption = "pardon";

    /// <summary>The default: the town judges by itself.</summary>
    public const string TownOption = "town";

    /// <summary>The accused.</summary>
    public int CulpritId { get; set; }

    /// <summary>The law they broke again.</summary>
    public LawId Law { get; set; }

    /// <summary>Their breaks in the year before the trial (0 for a false charge); later ones don't count in this ruling.</summary>
    public int BreaksAtRaise { get; set; }

    /// <summary>The last law they had broken by then, however long ago; null if none.</summary>
    public LawId? LastLaw { get; set; }

    /// <summary>True if they were hungry when they broke <see cref="LastLaw"/>; null if they never broke one. Not on the card, only in the inspector.</summary>
    public bool? MadeHungry { get; set; }

    /// <summary>Who brought the case out of a grudge, if anyone did.</summary>
    public int? AccuserId { get; set; }

    /// <summary>The accuser's grudge against them as it stood then: the accuser may forget it, or die, while the case is open.</summary>
    public CrossedGrudge? Grudge { get; set; }

    /// <summary>True if the accused did not do it (hidden: the inspector shows no break this year, the card says nothing).</summary>
    public bool IsFalse { get; set; }

    /// <summary>The friend who begs for mercy, if the accused has one.</summary>
    public int? PleaderId { get; set; }

    /// <summary>The plea as the card shows it; empty without a pleader.</summary>
    public string Plea { get; set; } = string.Empty;

    /// <inheritdoc />
    public override string KindId => KindName;

    /// <inheritdoc />
    public override int? SubjectId => CulpritId;
}
