using System.Reflection;
using Spg.Core.Judgment;

namespace Spg.Core.Tests.Judgment;

/// <summary>Plan §3.2: the judgment module must not depend on town types (it will be reused in another game).</summary>
public sealed class JudgmentIsolationTests
{
    [Fact]
    public void JudgmentTypes_OnlyReferenceSystemOrJudgmentTypes()
    {
        var assembly = typeof(ActionLog).Assembly;
        var offenders = new List<string>();
        foreach (var type in assembly.GetTypes().Where(t => t.Namespace?.StartsWith("Spg.Core.Judgment", StringComparison.Ordinal) == true))
        {
            const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
            var used = type.GetFields(all).Select(f => f.FieldType)
                .Concat(type.GetProperties(all).Select(p => p.PropertyType))
                .Concat(type.GetMethods(all).SelectMany(m => m.GetParameters().Select(p => p.ParameterType).Append(m.ReturnType)))
                .Concat(type.GetConstructors(all).SelectMany(c => c.GetParameters().Select(p => p.ParameterType)));

            foreach (var t in used.SelectMany(Flatten))
            {
                if (t.Assembly == assembly && t.Namespace?.StartsWith("Spg.Core.Judgment", StringComparison.Ordinal) != true)
                {
                    offenders.Add($"{type.Name} -> {t.FullName}");
                }
            }
        }

        Assert.True(offenders.Count == 0, string.Join("; ", offenders.Distinct()));
    }

    private static IEnumerable<Type> Flatten(Type t)
    {
        yield return t;
        if (t.HasElementType)
        {
            foreach (var e in Flatten(t.GetElementType()!))
            {
                yield return e;
            }
        }

        foreach (var g in t.IsGenericType ? t.GetGenericArguments() : [])
        {
            foreach (var e in Flatten(g))
            {
                yield return e;
            }
        }
    }
}
