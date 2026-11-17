using System.Text.Json.Serialization;

namespace Spg.Core.Model;

/// <summary>
/// Everything the town is waiting on its god for, oldest first – one queue for every kind of <see cref="Demand"/>, so
/// the card, the order and the ids are the same for prayers and whatever kinds come later. Holds data only: which
/// demands are raised, granted or lapsed is decided by each kind's system.
/// </summary>
public sealed class DemandQueue
{
    /// <summary>Open demands, oldest first.</summary>
    public List<Demand> Open { get; set; } = new();

    /// <summary>Id the next demand will get.</summary>
    public int NextId { get; set; } = 1;

    [JsonIgnore]
    public int Count => Open.Count;

    /// <summary>The demand that has waited longest – the one the card shows – or null when nobody is asking.</summary>
    [JsonIgnore]
    public Demand? Front => Open.Count > 0 ? Open[0] : null;

    /// <summary>Hands out the next id. Ids are never reused within a run.</summary>
    public int TakeId() => NextId++;

    /// <summary>Puts a newly raised demand at the back of the queue.</summary>
    public void Add(Demand demand) => Open.Add(demand);

    /// <summary>Takes a demand out of the queue (answered, lapsed or moot). False if it was not open.</summary>
    public bool Remove(Demand demand) => Open.Remove(demand);

    /// <summary>The open demand of kind <typeparamref name="T"/> with this id, or null.</summary>
    public T? Find<T>(int id)
        where T : Demand
    {
        foreach (var demand in Open)
        {
            if (demand.Id == id && demand is T found)
            {
                return found;
            }
        }

        return null;
    }

    /// <summary>The open demands of kind <typeparamref name="T"/>, oldest first, as a snapshot.</summary>
    public List<T> All<T>()
        where T : Demand
    {
        var all = new List<T>();
        foreach (var demand in Open)
        {
            if (demand is T found)
            {
                all.Add(found);
            }
        }

        return all;
    }

    /// <summary>True if any open demand of kind <typeparamref name="T"/> matches.</summary>
    public bool Any<T>(Func<T, bool> match)
        where T : Demand
    {
        foreach (var demand in Open)
        {
            if (demand is T found && match(found))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Takes every open demand of kind <typeparamref name="T"/> out of the queue and returns them, oldest first.</summary>
    public List<T> TakeAll<T>()
        where T : Demand
    {
        var taken = All<T>();
        Open.RemoveAll(d => d is T);
        return taken;
    }
}
