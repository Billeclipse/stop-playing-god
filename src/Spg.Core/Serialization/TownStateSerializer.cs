using System.Text.Json;
using System.Text.Json.Serialization;
using Spg.Core.Model;

namespace Spg.Core.Serialization;

/// <summary>
/// The one JSON format for <see cref="TownState"/>. Save/load and determinism tests both use it, so
/// "two states are equal" simply means "their JSON is equal".
/// </summary>
public static class TownStateSerializer
{
    /// <summary>Options used for state JSON.</summary>
    public static JsonSerializerOptions Options { get; } = CreateOptions();

    public static string Serialize(TownState state) => JsonSerializer.Serialize(state, Options);

    public static TownState Deserialize(string json) =>
        JsonSerializer.Deserialize<TownState>(json, Options) ?? throw new InvalidDataException("Empty state JSON.");

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false,
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
