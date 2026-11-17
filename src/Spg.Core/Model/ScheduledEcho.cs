namespace Spg.Core.Model;

/// <summary>
/// A consequence that comes back later (docs/design-v0.2.md: echoes) – a pardoned thief steals again, strangers who
/// were sent away return as raiders. Scheduled when an option is applied, fired by
/// <see cref="Spg.Core.Systems.EchoSystem"/> on its tick. Plain data, part of the saved state.
/// </summary>
public sealed class ScheduledEcho
{
    /// <summary>A pardoned culprit breaks the same law again.</summary>
    public const string Reoffend = "reoffend";

    /// <summary>Turned-away strangers come back as raiders.</summary>
    public const string Raid = "raid";

    public long Tick { get; set; }

    /// <summary><see cref="Reoffend"/> or <see cref="Raid"/>.</summary>
    public string Kind { get; set; } = string.Empty;

    public int? VillagerId { get; set; }

    public LawId? Law { get; set; }
}
