namespace Spg.Core.Model;

/// <summary>What a tale is about; decides what those who hear it feel (docs/design-v0.3.md §B5 #3).</summary>
public enum TaleKind
{
    Theft,

    /// <summary>A violent death: smitten, or killed by a mob.</summary>
    Death,

    /// <summary>The god let an accused off.</summary>
    Pardon,

    /// <summary>The god absolved someone who confessed; they tell it themselves.</summary>
    Mercy,
}
