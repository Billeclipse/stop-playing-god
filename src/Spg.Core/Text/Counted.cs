using System.Globalization;

namespace Spg.Core.Text;

/// <summary>
/// A count with the word that agrees with it: "1 villager", "3 villagers", "0 divine acts". The word is singular
/// exactly when the number *prints* as "1", so "0.96 days" formatted as "0" reads "1 day". One rule for every count the
/// player reads – the feed, the inspector, the tooltips, the Verdict's stats and its reasons (<c>ReasonText</c>'s
/// <c>{count|one|many}</c> form) – because English plurals kept slipping through hand-written strings (QA B06, D101).
/// </summary>
public static class Counted
{
    /// <summary>The count, formatted with <paramref name="format"/> (invariant culture), a space and the agreeing word.</summary>
    public static string Of(double count, string one, string many, string format = "0")
    {
        var printed = count.ToString(format, CultureInfo.InvariantCulture);
        return $"{printed} {Word(printed, one, many)}";
    }

    /// <summary>The word that agrees with a number already printed as <paramref name="printed"/>.</summary>
    public static string Word(string printed, string one, string many) => printed == "1" ? one : many;
}
