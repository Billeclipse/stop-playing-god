using System.Reflection;
using System.Text.RegularExpressions;
using Spg.Core.Judgment;

namespace Spg.Core.Tests.Judgment;

/// <summary>
/// Every reason template in verdict.json must read correctly for one thing and for several
/// ("1 person" / "2 people", "1 time" / "2 times", …). Templates are found by reflection, so new ones are covered.
/// </summary>
public sealed partial class ReasonTemplateTests
{
    public static IEnumerable<object[]> Templates()
    {
        var config = JudgmentFixture.Config;
        foreach (var section in typeof(VerdictConfig).GetProperties().Select(p => p.GetValue(config)).OfType<object>())
        {
            foreach (var p in section.GetType().GetProperties().Where(p => p.PropertyType == typeof(string) && p.Name.EndsWith("Text", StringComparison.Ordinal)))
            {
                yield return [$"{section.GetType().Name}.{p.Name}", (string)p.GetValue(section)!];
            }
        }
    }

    [Theory]
    [MemberData(nameof(Templates))]
    public void Template_ReadsCorrectly_ForOneAndForTwo(string name, string template)
    {
        foreach (var n in new[] { 1.0, 2.0 })
        {
            var text = ReasonText.Format(
                template,
                ("count", n), ("total", n), ("innocent", n), ("years", n), ("rate", n), ("value", 50.0), ("chaos", 50.0),
                ("crime", "Rest Day"), ("phrase", "smiting"), ("mostly", string.Empty), ("span", string.Empty), ("what", "how it ended"));

            Assert.DoesNotContain("{", text);
            Assert.DoesNotContain("}", text);
            Assert.DoesNotMatch(WrongForOne(), n == 1 ? text : string.Empty);
            Assert.DoesNotMatch(WrongForTwo(), n == 2 ? text : string.Empty);
            _ = name;
        }
    }

    [Fact]
    public void AllTemplates_AreFound()
    {
        Assert.True(Templates().Count() >= 19, $"found {Templates().Count()}");
    }

    [Theory]
    [InlineData(1.0, "You smote 1 person.")]
    [InlineData(2.0, "You smote 2 people.")]
    [InlineData(0.0, "You smote 0 people.")]
    [InlineData(1.02, "You smote 1 person.")]
    [InlineData(1.5, "You smote 1.5 people.")]
    public void Plural_FollowsHowTheNumberIsPrinted(double count, string expected)
    {
        Assert.Equal(expected, ReasonText.Format("You smote {count} {count|person|people}.", ("count", count)));
    }

    [Fact]
    public void Plural_WithUnknownKey_IsLeftAlone()
    {
        Assert.Equal("{n|a|b}", ReasonText.Format("{n|a|b}", ("count", 1)));
    }

    [GeneratedRegex(@"\b1 (people|times|years|victims|lives)\b")]
    private static partial Regex WrongForOne();

    [GeneratedRegex(@"\b2 (person|time|year|victim|life)\b")]
    private static partial Regex WrongForTwo();
}
