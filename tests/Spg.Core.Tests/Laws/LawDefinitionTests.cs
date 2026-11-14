using System.Text.Json;
using Spg.Core.Commands;
using Spg.Core.Config;
using Spg.Core.Events;
using Spg.Core.Laws;
using Spg.Core.Model;
using Spg.Core.Tests.Support;

namespace Spg.Core.Tests.Laws;

/// <summary>A law is one config entry plus one rule; everything else finds it by id.</summary>
public sealed class LawDefinitionTests
{
    [Fact]
    public void EveryConfiguredLaw_HasARule_AndEveryRuleIsConfigured()
    {
        var configured = TestConfig.Default.Laws.Definitions.Select(d => d.Id).ToList();
        Assert.Equal(configured.Count, configured.Distinct().Count());
        Assert.All(configured, id => Assert.NotNull(LawRegistry.Find(id)));
        Assert.All(LawRegistry.Rules, rule => Assert.NotNull(TestConfig.Default.Laws.Find(rule.Id)));
    }

    [Fact]
    public void Tooltips_HaveEveryPlaceholderFilled()
    {
        var config = TestConfig.Default;
        foreach (var law in config.Laws.Definitions)
        {
            var text = LawTooltip.For(config, law.Id);
            Assert.False(string.IsNullOrWhiteSpace(text));
            Assert.DoesNotContain("{", text, StringComparison.Ordinal);
        }

        Assert.Contains($"{config.Laws.WorshipHour:00}:00", LawTooltip.For(config, WorshipLaw.Key), StringComparison.Ordinal);
    }

    [Fact]
    public void LawId_SerializesAsAPlainString()
    {
        Assert.Equal("\"RestDay\"", JsonSerializer.Serialize(RestDayLaw.Key));
        Assert.Equal(RestDayLaw.Key, JsonSerializer.Deserialize<LawId>("\"RestDay\""));
    }

    [Fact]
    public void DecreeingAnUnknownLaw_IsRejected()
    {
        var w = new TestWorld();
        Assert.False(new SetLawCommand(new LawId("Curfew"), true).Apply(w.Ctx));
        Assert.Empty(w.State.ActiveLaws);
        Assert.Single(w.EventsOf<CommandRejected>());
    }

    [Fact]
    public void ALawWithoutARule_IsReportedByValidation()
    {
        var laws = TestConfig.Default.Laws;
        var orphan = laws.Definitions[0] with { Id = new LawId("Curfew") };
        var config = TestConfig.Default with { Laws = laws with { Definitions = [.. laws.Definitions, orphan] } };
        Assert.Contains(config.Validate(), e => e.Contains("laws.Curfew", StringComparison.Ordinal));
    }

    [Fact]
    public void DuplicateLawIds_AreReportedByValidation()
    {
        var laws = TestConfig.Default.Laws;
        var config = TestConfig.Default with { Laws = laws with { Definitions = [.. laws.Definitions, laws.Definitions[0]] } };
        Assert.Contains(config.Validate(), e => e.Contains("ids must be unique", StringComparison.Ordinal));
    }
}
