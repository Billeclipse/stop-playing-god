using Godot;

namespace StopPlayingGod;

/// <summary>A short scrolling list of the latest notable events ("A house burned down").</summary>
public sealed partial class EventFeed : VBoxContainer
{
    private const int MaxLines = 9;

    public void Add(string text, Color? colour = null)
    {
        var label = Ui.Label(text, 12, colour ?? Palette.TextDim);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(270, 0);
        AddChild(label);
        MoveChild(label, 0);
        while (GetChildCount() > MaxLines)
        {
            var last = GetChild(GetChildCount() - 1);
            RemoveChild(last);
            last.QueueFree();
        }
    }

    public void Clear()
    {
        foreach (var child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }
    }
}
