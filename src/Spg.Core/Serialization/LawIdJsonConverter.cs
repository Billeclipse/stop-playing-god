using System.Text.Json;
using System.Text.Json.Serialization;
using Spg.Core.Model;

namespace Spg.Core.Serialization;

/// <summary>Writes a <see cref="LawId"/> as its plain string, in config files and in saved town state alike.</summary>
public sealed class LawIdJsonConverter : JsonConverter<LawId>
{
    public override LawId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        new(reader.GetString() ?? throw new JsonException("A law id must be a string."));

    public override void Write(Utf8JsonWriter writer, LawId value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.Value);
}
