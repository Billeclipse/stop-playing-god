using System.Reflection;
using System.Xml.Linq;

namespace Spg.Core.Tests;

/// <summary>Plan §3.3: every public Core type has an XML doc comment explaining why it exists.</summary>
public sealed class DocumentationTests
{
    [Fact]
    public void EveryPublicType_HasSummary() => AssertDocumented(typeof(Simulation).Assembly);

    /// <summary>The playtest log library (D88) follows the same rule.</summary>
    [Fact]
    public void EveryPublicPlaytestType_HasSummary() => AssertDocumented(typeof(Spg.Playtest.PlaytestLog).Assembly);

    /// <summary>The playtest library is plain C#: no Godot, and not even Core – the host passes plain values in.</summary>
    [Fact]
    public void Playtest_ReferencesNeitherGodotNorCore()
    {
        var refs = typeof(Spg.Playtest.PlaytestLog).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty).ToList();
        Assert.DoesNotContain(refs, n => n.Contains("Godot", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("Spg.Core", refs);
    }

    private static void AssertDocumented(Assembly assembly)
    {
        var xmlPath = Path.ChangeExtension(assembly.Location, ".xml");
        Assert.True(File.Exists(xmlPath), $"Missing {xmlPath}");
        var documented = XDocument.Load(xmlPath)
            .Descendants("member")
            .Select(m => (string?)m.Attribute("name"))
            .Where(n => n is not null && n.StartsWith("T:", StringComparison.Ordinal))
            .Select(n => n![2..])
            .ToHashSet();

        var missing = assembly.GetExportedTypes()
            .Where(t => !t.IsNested)
            .Select(t => t.FullName!)
            .Where(n => !documented.Contains(n))
            .ToList();

        Assert.True(missing.Count == 0, "Undocumented public types: " + string.Join(", ", missing));
    }

    [Fact]
    public void Core_DoesNotReferenceGodot()
    {
        var refs = typeof(Simulation).Assembly.GetReferencedAssemblies().Select(a => a.Name ?? string.Empty);
        Assert.DoesNotContain(refs, n => n.Contains("Godot", StringComparison.OrdinalIgnoreCase));
    }
}
