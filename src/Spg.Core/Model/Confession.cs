namespace Spg.Core.Model;

/// <summary>
/// A faithful thief whose friend saw them confesses to the god (docs/design-v0.3.md §B6). The deciding facts are fixed when
/// the card is raised. Plain data; <see cref="Spg.Core.Demands.ConfessionKind"/> owns the rules.
/// </summary>
public sealed class Confession : Demand
{
    /// <summary>Id of the confession kind among demands.</summary>
    public const string KindName = "confession";

    public const string AbsolveOption = "absolve";

    public const string PunishOption = "punish";

    /// <summary>The default: the town sets a penance.</summary>
    public const string PenanceOption = "penance";

    public int ConfessorId { get; set; }

    /// <summary>True if they were hungry when they stole (hidden: the inspector shows it, the card does not).</summary>
    public bool MadeHungry { get; set; }

    /// <summary>Their law breaks in the year before the confession.</summary>
    public int BreaksAtRaise { get; set; }

    /// <inheritdoc />
    public override string KindId => KindName;

    /// <inheritdoc />
    public override int? SubjectId => ConfessorId;
}
