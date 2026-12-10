namespace StopPlayingGod;

/// <summary>
/// Priority, game-hour span and catalog key of each <see cref="EmoteKind"/> (D93). Priorities follow design-v0.3 B6 –
/// violence &gt; grief &gt; anger &gt; love &gt; chatter – with the law broken as "violence", hunger slotted between anger and
/// love, and music and sleep as chatter; when the budget is full the lowest go first.
/// </summary>
public static class EmoteKinds
{
    public static int Priority(EmoteKind kind) => kind switch
    {
        EmoteKind.Alert => 50,
        EmoteKind.Sad => 40,
        EmoteKind.Anger => 30,
        EmoteKind.Hungry => 25,
        EmoteKind.Heart => 20,
        _ => 10,
    };

    /// <summary>How long the balloon stays, in game hours (anger lasts as long as the riot instead).</summary>
    public static float Hours(EmoteKind kind) => kind switch
    {
        EmoteKind.Alert => 12,
        EmoteKind.Sad => 16,
        EmoteKind.Anger => VillagersLayer.RiotHours,
        EmoteKind.Hungry => 10,
        EmoteKind.Heart => 12,
        EmoteKind.Music => 6,
        _ => 8,
    };

    public static string Key(EmoteKind kind) => kind switch
    {
        EmoteKind.Alert => SpriteKeys.EmoteAlert,
        EmoteKind.Sad => SpriteKeys.EmoteSad,
        EmoteKind.Anger => SpriteKeys.EmoteAnger,
        EmoteKind.Hungry => SpriteKeys.EmoteFood,
        EmoteKind.Heart => SpriteKeys.EmoteHeart,
        EmoteKind.Music => SpriteKeys.EmoteMusic,
        _ => SpriteKeys.EmoteSleep,
    };

    /// <summary>Every kind, in priority order (highest first).</summary>
    public static readonly IReadOnlyList<EmoteKind> All =
        [EmoteKind.Alert, EmoteKind.Sad, EmoteKind.Anger, EmoteKind.Hungry, EmoteKind.Heart, EmoteKind.Music, EmoteKind.Sleep];
}
