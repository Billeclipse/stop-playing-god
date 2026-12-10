using Godot;

namespace StopPlayingGod;

/// <summary>The real anchors: heads from <see cref="VillagersLayer"/> (drawn people only) and roofs from <see cref="BuildingsLayer"/>.</summary>
public sealed class MapEmoteAnchors(VillagersLayer villagers, BuildingsLayer buildings) : IEmoteAnchors
{
    public bool TryVillagerHead(int villagerId, out Vector2 head) => villagers.TryHead(villagerId, out head);

    public bool TryHouseTop(int houseId, out Vector2 top) => buildings.TryHouseTop(houseId, out top);
}
