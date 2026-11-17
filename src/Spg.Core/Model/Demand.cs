using System.Text.Json.Serialization;

namespace Spg.Core.Model;

/// <summary>
/// Something the town asks of its god and waits for: a prayer today, a trial or strangers at the gate later
/// (docs/design-v0.2.md). Every demand is shown on the same card and either answered or left to lapse at
/// <see cref="ExpiresTick"/>, so what all of them share lives here and each kind adds only its own facts. Plain data;
/// each kind's system owns its rules.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$demand")]
[JsonDerivedType(typeof(Petition), "prayer")]
public abstract class Demand
{
    /// <summary>Unique among all demands of a run, whatever their kind (see <see cref="DemandQueue.TakeId"/>).</summary>
    public int Id { get; set; }

    public long RaisedTick { get; set; }

    /// <summary>Tick at which an unanswered demand lapses.</summary>
    public long ExpiresTick { get; set; }

    /// <summary>What is asked and by whom, e.g. "Mara Alder prays for food".</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>The asker's own words.</summary>
    public string Speech { get; set; } = string.Empty;
}
