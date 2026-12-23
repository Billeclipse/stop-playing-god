namespace StopPlayingGod;

/// <summary>The one-shot effects the god's powers make (D93).</summary>
public enum FxBurstKind
{
    None,
    Smite,
    Bless,
    Inspire,

    /// <summary>A law was decreed.</summary>
    Decreed,

    /// <summary>A law was lifted.</summary>
    Repealed,
}
