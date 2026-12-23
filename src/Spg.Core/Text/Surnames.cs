namespace Spg.Core.Text;

/// <summary>
/// What a family is called by its surname: "Alders", but "Oakeses" (QA B06). One rule for the feud card, its buttons and
/// the feed.
/// </summary>
public static class Surnames
{
    /// <summary>The surname in the plural.</summary>
    public static string Plural(string surname) => surname + (surname.EndsWith('s') ? "es" : "s");
}
