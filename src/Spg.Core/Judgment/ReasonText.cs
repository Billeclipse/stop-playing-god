using System.Globalization;

namespace Spg.Core.Judgment;

/// <summary>
/// Fills "{name}" placeholders in reason templates. Templates live in config so the wording (and later,
/// translations) can change without code changes.
/// </summary>
public static class ReasonText
{
    public static string Format(string template, params (string Key, object Value)[] values)
    {
        var text = template;
        foreach (var (key, value) in values)
        {
            var formatted = value switch
            {
                double d => d.ToString(Math.Abs(d - Math.Round(d)) < 0.05 ? "0" : "0.0", CultureInfo.InvariantCulture),
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString() ?? string.Empty,
            };
            text = text.Replace("{" + key + "}", formatted, StringComparison.Ordinal);
        }

        return text;
    }

    /// <summary>Maps a value onto [-1, 1]: <paramref name="best"/> → +1, <paramref name="worst"/> → −1, linear between.</summary>
    public static double Scale(double value, double best, double worst)
    {
        if (Math.Abs(best - worst) < 1e-12)
        {
            return 0;
        }

        var t = (value - worst) / (best - worst);
        return Math.Clamp((t * 2) - 1, -1, 1);
    }
}
