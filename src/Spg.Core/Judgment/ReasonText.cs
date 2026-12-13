using System.Globalization;
using System.Text.RegularExpressions;

namespace Spg.Core.Judgment;

/// <summary>
/// Fills placeholders in reason templates. Templates live in config so the wording (and later, translations) can
/// change without code changes. Two forms:
/// <c>{name}</c> → the value; <c>{name|singular|plural}</c> → the word that agrees with that value
/// (singular when it prints as "1"), e.g. "You smote {count} {count|person|people}".
/// </summary>
public static partial class ReasonText
{
    public static string Format(string template, params (string Key, object Value)[] values)
    {
        var formatted = values.ToDictionary(v => v.Key, v => FormatValue(v.Value), StringComparer.Ordinal);

        var text = PluralPattern().Replace(template, m =>
            formatted.TryGetValue(m.Groups["key"].Value, out var value)
                ? Text.Counted.Word(value, m.Groups["one"].Value, m.Groups["many"].Value)
                : m.Value);

        foreach (var (key, value) in formatted)
        {
            text = text.Replace("{" + key + "}", value, StringComparison.Ordinal);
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

    private static string FormatValue(object value) => value switch
    {
        double d => d.ToString(Math.Abs(d - Math.Round(d)) < 0.05 ? "0" : "0.0", CultureInfo.InvariantCulture),
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? string.Empty,
    };

    [GeneratedRegex(@"\{(?<key>\w+)\|(?<one>[^|{}]*)\|(?<many>[^|{}]*)\}")]
    private static partial Regex PluralPattern();
}
