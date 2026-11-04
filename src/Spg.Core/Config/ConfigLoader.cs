using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Spg.Core.Config;

/// <summary>
/// Loads <see cref="GameConfig"/> from JSON. The defaults are embedded in Spg.Core.dll so every host
/// (tests, SimRunner, Godot) gets identical numbers without caring about file paths.
/// Unknown or missing keys are errors – a typo in balance.json must never silently fall back to 0.
/// </summary>
public static class ConfigLoader
{
    /// <summary>Embedded resource name of the default balance file.</summary>
    public const string BalanceResource = "Spg.Core.Data.balance.json";

    /// <summary>Embedded resource name of the default names file.</summary>
    public const string NamesResource = "Spg.Core.Data.names.json";

    /// <summary>Embedded resource name of the default verdict file.</summary>
    public const string VerdictResource = "Spg.Core.Data.verdict.json";

    /// <summary>Serializer options used for all config files.</summary>
    public static JsonSerializerOptions JsonOptions { get; } = CreateOptions();

    /// <summary>Loads the built-in default configuration.</summary>
    public static GameConfig LoadDefault() =>
        Load(ReadResource(BalanceResource), ReadResource(NamesResource), ReadResource(VerdictResource));

    /// <summary>Parses a balance JSON document (and optional names JSON).</summary>
    public static GameConfig Load(string balanceJson, string? namesJson = null, string? verdictJson = null)
    {
        var config = JsonSerializer.Deserialize<GameConfig>(balanceJson, JsonOptions)
            ?? throw new InvalidDataException("balance.json is empty.");

        if (namesJson is not null)
        {
            var names = JsonSerializer.Deserialize<NamesConfig>(namesJson, JsonOptions)
                ?? throw new InvalidDataException("names.json is empty.");
            config = config with { Names = names };
        }

        if (verdictJson is not null)
        {
            var verdict = JsonSerializer.Deserialize<Judgment.VerdictConfig>(verdictJson, JsonOptions)
                ?? throw new InvalidDataException("verdict.json is empty.");
            config = config with { Verdict = verdict };
        }

        var errors = config.Validate();
        if (errors.Count > 0)
        {
            throw new InvalidDataException("Invalid balance config:\n  " + string.Join("\n  ", errors));
        }

        return config;
    }

    /// <summary>Loads a balance file from disk (e.g. a tuned copy passed to SimRunner).</summary>
    public static GameConfig LoadFile(string balancePath) =>
        Load(File.ReadAllText(balancePath), ReadResource(NamesResource), ReadResource(VerdictResource));

    /// <summary>Reads one of the embedded default JSON files.</summary>
    public static string ReadResource(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded resource '{name}' not found.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        };
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
