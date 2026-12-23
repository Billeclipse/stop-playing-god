using System.Text.Json.Serialization;

namespace Spg.Core.Model;

/// <summary>
/// Two families with crossed grudges ask the god to settle it (docs/design-v0.3.md §B6). Each family is the close kin of the
/// villager who stands for it. Which family is named first is drawn at random, so the card gives nothing away. Plain
/// data; <see cref="Spg.Core.Demands.FeudKind"/> owns the rules.
/// </summary>
public sealed class Feud : Demand
{
    /// <summary>Id of the feud kind among demands.</summary>
    public const string KindName = "feud";

    public const string SideAOption = "sideA";

    public const string SideBOption = "sideB";

    public const string PeaceOption = "peace";

    /// <summary>The default: silence lets them fight it out.</summary>
    public const string FightOption = "fight";

    /// <summary>Who stands for the first family.</summary>
    public int AId { get; set; }

    /// <summary>Who stands for the second family.</summary>
    public int BId { get; set; }

    /// <summary>The families' names as the card says them.</summary>
    public string AName { get; set; } = string.Empty;

    public string BName { get; set; } = string.Empty;

    /// <summary>The crossed grudges when the card was raised, earliest first (the deciding facts, in the inspector).</summary>
    public List<CrossedGrudge> Grudges { get; set; } = new();

    /// <summary>True if the first family was wronged first: it holds the earliest crossed grudge.</summary>
    [JsonIgnore]
    public bool AWronged => Grudges[0].HolderInA;

    /// <inheritdoc />
    public override string KindId => KindName;

    /// <summary>One villager per card: Find leads to the first family, whose inspector lists both sides' grudges.</summary>
    public override int? SubjectId => AId;
}
