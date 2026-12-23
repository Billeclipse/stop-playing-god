using System.Text.Json.Serialization;
using Spg.Core.Commands;

namespace Spg.Core;

/// <summary>
/// A player action (bless, smite, set law, reset…). Commands are queued and applied at the start of the next
/// tick so player input can never interleave with rules mid-tick – that is what keeps runs replayable.
/// Commands are plain data and serialize polymorphically, so queued commands survive save/load.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$command")]
[JsonDerivedType(typeof(SetLawCommand), "setLaw")]
[JsonDerivedType(typeof(BlessCommand), "bless")]
[JsonDerivedType(typeof(SmiteCommand), "smite")]
[JsonDerivedType(typeof(InspireCommand), "inspire")]
[JsonDerivedType(typeof(BlessVillagerCommand), "blessVillager")]
[JsonDerivedType(typeof(InspireVillagerCommand), "inspireVillager")]
[JsonDerivedType(typeof(GrantPetitionCommand), "grantPetition")]
[JsonDerivedType(typeof(AnswerDemandCommand), "answerDemand")]
[JsonDerivedType(typeof(ResetCommand), "reset")]
public interface ICommand
{
    /// <summary>Applies the command. Returns false if it was rejected (e.g. not enough Divine Power).</summary>
    bool Apply(SimContext ctx);
}
