namespace StopPlayingGod;

/// <summary>
/// JSON shape of the catalog's <c>people</c> block: presentation-only crowd, body and emote settings (D90, D92, D93) that
/// live with the art rather than in Core's JSON, because they change only what is drawn, never what happens.
/// </summary>
public sealed record CatalogPeople(int CrowdCap, float ChildScale, int EmoteBudget);
