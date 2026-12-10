using Godot;

namespace StopPlayingGod;

/// <summary>
/// Where an emote can be drawn this frame (D93). A villager anchor exists only while that villager is DRAWN – not
/// indoors and not hidden by the crowd cap – so no balloon ever floats over someone the map does not show. The SmokeTest
/// swaps in synthetic anchors to fire 50 triggers at once in a town of a dozen people.
/// </summary>
public interface IEmoteAnchors
{
    /// <summary>The top of a drawn villager's head (world pixels); false if they are not drawn.</summary>
    bool TryVillagerHead(int villagerId, out Vector2 head);

    /// <summary>The top of a house's roof (world pixels); false if there is no such house.</summary>
    bool TryHouseTop(int houseId, out Vector2 top);
}
