using System.Reflection;
using System.Xml.Linq;

namespace Spg.Core.Tests;

/// <summary>Plan §3.3: every public Core type has an XML doc comment explaining why it exists.</summary>
public sealed class DocumentationTests
{
    [Fact]
    public void EveryPublicType_HasSummary()
    {
        var assembly = typeof(Simulation).Assembly;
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
