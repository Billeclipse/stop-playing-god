using Godot;

namespace StopPlayingGod;

/// <summary>
/// The one list of keyboard bindings. <see cref="Main"/> handles exactly these keys (the playtest markers are
/// <see cref="PlaytestTap"/>'s) and every hint in the UI is built from <see cref="Name"/>, so a hint can never drift
/// from the real binding.
/// </summary>
public static class KeyBindings
{
    public const Key Pause = Key.Space;
    public const Key Bless = Key.B;
    public const Key Smite = Key.X;
    public const Key Inspire = Key.I;

    /// <summary>Held with Bless or Inspire (key or button): only the selected villager, for less (v0.3 I3).</summary>
    public const Key One = Key.Shift;
    public const Key Recentre = Key.C;
    public const Key Legend = Key.L;
    public const Key Board = Key.V;
    public const Key Deselect = Key.Escape;

    // Playtest markers (docs/playtest-1a.md), handled by PlaytestTap while the playtest log records. Not F6/F7/F8:
    // the Godot editor uses those to run the scene, pause and stop (D88).
    public const Key MarkGood = Key.G;
    public const Key MarkTooMuch = Key.T;
    public const Key MarkBored = Key.N;

    /// <summary>Key for the n-th selectable speed (1, 2, 3, …).</summary>
    public static Key Speed(int index) => Key.Key1 + index;

    /// <summary>Index of the speed bound to <paramref name="key"/>, or -1.</summary>
    public static int SpeedIndex(Key key) => key is >= Key.Key1 and <= Key.Key9 ? (int)(key - Key.Key1) : -1;

    /// <summary>How a key is written in hints ("B", "Space", "1").</summary>
    public static string Name(Key key) => OS.GetKeycodeString(key);
}
