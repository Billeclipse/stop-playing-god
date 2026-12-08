namespace StopPlayingGod;

/// <summary>
/// JSON shape of the catalog's <c>people</c> block: presentation-only crowd and body settings (D90, D92) that live with
/// the art rather than in Core's JSON, because they change only what is drawn, never what happens.
/// </summary>
public sealed record CatalogPeople(int CrowdCap, float ChildScale);
