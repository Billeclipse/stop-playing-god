using Spg.Core.Config;
using Spg.Core.Model;

namespace Spg.Core.Laws;

/// <summary>
/// Builds a law's tooltip from its configured text and the values its rule supplies, so the presentation shows a
/// law without knowing which laws exist.
/// </summary>
public static class LawTooltip
{
    public static string For(GameConfig config, LawId id)
    {
        var text = config.Laws.Get(id).Tooltip;
        foreach (var (key, value) in LawRegistry.Get(id).TooltipValues(config))
        {
            text = text.Replace("{" + key + "}", value, StringComparison.Ordinal);
        }

        return text;
    }
}
