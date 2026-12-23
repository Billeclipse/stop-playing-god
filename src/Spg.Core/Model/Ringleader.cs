namespace Spg.Core.Model;

/// <summary>
/// The town brings a ringleader before the god (docs/design-v0.3.md §B6). Plain data; <see cref="Spg.Core.Demands.RingleaderKind"/>
/// owns the rules. What decides it – did they ever break a law – is read from the villager: it can only grow.
/// </summary>
public sealed class Ringleader : Demand
{
    /// <summary>Id of the ringleader kind among demands.</summary>
    public const string KindName = "ringleader";

    public const string SmiteOption = "smite";

    public const string InspireOption = "inspire";

    /// <summary>The default: nobody does anything.</summary>
    public const string BurnOutOption = "burnOut";

    public int LeaderId { get; set; }

    /// <inheritdoc />
    public override string KindId => KindName;

    /// <inheritdoc />
    public override int? SubjectId => LeaderId;
}
