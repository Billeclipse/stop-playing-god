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
[JsonDerivedType(typeof(Trial), "trial")]
[JsonDerivedType(typeof(Strangers), "strangers")]
[JsonDerivedType(typeof(Confession), "confession")]
[JsonDerivedType(typeof(Feud), "feud")]
[JsonDerivedType(typeof(Ringleader), "ringleader")]
[JsonDerivedType(typeof(Prophecy), "prophet")]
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

    /// <summary>The answers the card offers, fixed when the demand was raised; exactly one is the default.</summary>
    public List<DemandOption> Options { get; set; } = new();

    /// <summary>Which kind of demand this is (the id its rules are registered under, e.g. "prayer").</summary>
    [JsonIgnore]
    public abstract string KindId { get; }

    /// <summary>The villager the demand is about (who prays, who is accused), or null when it concerns the whole town.</summary>
    [JsonIgnore]
    public abstract int? SubjectId { get; }

    /// <summary>What the town does by itself when the countdown runs out.</summary>
    [JsonIgnore]
    public DemandOption Default => Options.Find(o => o.IsDefault) ?? throw new InvalidOperationException($"Demand {Id} has no default option.");

    /// <summary>The option with this id, or null.</summary>
    public DemandOption? Option(string id) => Options.Find(o => o.Id == id);
}
