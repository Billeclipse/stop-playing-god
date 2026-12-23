using System.Text.Json.Serialization;

namespace Spg.Core.Model;

/// <summary>
/// The prophet says the god forbids, or allows, what one of the laws is about (docs/design-v0.3.md §B6, D122). Whether that is
/// true is fixed when they speak, so no later decree can change it. Plain data; <see cref="Spg.Core.Demands.ProphetKind"/> owns the rules.
/// </summary>
public sealed class Prophecy : Demand
{
    /// <summary>Id of the prophet kind among demands.</summary>
    public const string KindName = "prophet";

    public const string ConfirmOption = "confirm";

    public const string DenounceOption = "denounce";

    /// <summary>The default: the claim stands.</summary>
    public const string StandOption = "stand";

    public int ProphetId { get; set; }

    /// <summary>The law the claim is about.</summary>
    public LawId Law { get; set; }

    /// <summary>True for "the god forbids it", false for "the god allows it".</summary>
    public bool Forbids { get; set; }

    /// <summary>Was the claim true by the laws active when it was made? Hosts must not show this during play.</summary>
    public bool IsTrue { get; set; }

    /// <summary>Was the law on when the prophet spoke – the deciding fact, in the inspector.</summary>
    [JsonIgnore]
    public bool LawWasOn => Forbids == IsTrue;

    /// <inheritdoc />
    public override string KindId => KindName;

    /// <inheritdoc />
    public override int? SubjectId => ProphetId;
}
