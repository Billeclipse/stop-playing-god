using System.Text.Json.Serialization;
using Spg.Core.Serialization;

namespace Spg.Core.Model;

/// <summary>
/// The id of a law, e.g. "RestDay". Laws are data (one entry in <c>laws.definitions</c> of balance.json), so the id
/// is a string key rather than an enum: state, events, commands and the UI refer to a law only by this id and look
/// everything else up in <see cref="Spg.Core.Config.LawsConfig"/>.
/// </summary>
[JsonConverter(typeof(LawIdJsonConverter))]
public readonly record struct LawId(string Value) : IComparable<LawId>
{
    /// <summary>Ordinal order, so sorted lists of laws serialize the same way everywhere.</summary>
    public int CompareTo(LawId other) => string.CompareOrdinal(Value, other.Value);

    public override string ToString() => Value;
}
