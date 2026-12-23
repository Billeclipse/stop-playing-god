using Godot;
using Spg.Core.Model;

namespace StopPlayingGod;

/// <summary>
/// How people walk (F1): at a person's pace, easing in and out, each a little different, so a crowd does not move as one.
/// Core moves someone several times a day, more often than anyone can walk it: a trip once begun is finished, whoever
/// arrives stays a while, and only then goes where Core has them by now – trips are skipped, never sped up. Only whoever
/// must be seen where Core has them (an open card's subject, a thief, a witness, a fighter) sets out at once and hurries.
/// </summary>
public static class Gait
{
    /// <summary>Walking pace at 1×, in tiles per real second (scaled by the game speed).</summary>
    public const float WalkTilesPerSecond = 3f;

    /// <summary>The pace of whoever is needed somewhere; with <see cref="PaceSpread"/> still below 5 at 1×.</summary>
    public const float HurryTilesPerSecond = 4.4f;

    /// <summary>People walk up to this share faster or slower than the pace above.</summary>
    public const float PaceSpread = 0.12f;

    private const float TilesPerSecondSquared = 8;
    private const float CreepTilesPerSecond = 0.3f;

    /// <summary>Game hours people stay where they walked to (plus up to as many again).</summary>
    private const float StayHours = 10;

    /// <summary>At most this many game hours until someone who stands around sets out.</summary>
    private const float ReactionHours = 3;

    /// <summary>A card's subject this many tiles behind Core hurries.</summary>
    private const float HurryFromTiles = 3;

    /// <summary>A stable fraction 0–1 for a villager; <paramref name="salt"/> gives another one.</summary>
    public static float Fraction(int id, int salt) => ((unchecked((uint)(id * 73856093) ^ (uint)(salt * 19349663)) * 2654435761u) >> 8 & 0xFFFF) / 65535f;

    /// <summary>Core has them at <paramref name="place"/> now; whoever stands idle sets out after a moment.</summary>
    public static void Want(Walker w, Vector2 place, Activity activity)
    {
        if (place != w.Wanted && !w.Moving && w.Stay <= 0)
        {
            w.Stay = ReactionHours * Fraction(w.Id, ++w.Trips);
        }

        w.Wanted = place;
        w.WantedActivity = activity;
    }

    /// <summary>Puts them there at once: a new world, or a town that is fast-forwarded faster than anyone could walk.</summary>
    public static void Place(Walker w, Vector2 place, Activity activity)
    {
        w.Position = w.Target = w.Wanted = place;
        w.Activity = w.WantedActivity = activity;
        w.Speed = w.Stay = 0;
    }

    /// <summary>One frame of walking: <paramref name="seconds"/> scaled by the game speed, <paramref name="hours"/> of game time.</summary>
    public static void Step(Walker w, float seconds, float hours, float tileSize)
    {
        Choose(w);
        var way = w.Target - w.Position;
        var distance = way.Length();
        w.Moving = distance > 0.5f;
        if (!w.Moving)
        {
            w.Position = w.Target;
            Rest(w, hours);
            return;
        }

        if (seconds <= 0)
        {
            return; // paused mid-step
        }

        var hurry = w.Called || (w.IsSubject && distance > HurryFromTiles * tileSize);
        var pace = (hurry ? HurryTilesPerSecond : WalkTilesPerSecond) * (1 - PaceSpread + (2 * PaceSpread * Fraction(w.Id, 0)));
        var brake = Mathf.Sqrt(2 * TilesPerSecondSquared * distance / tileSize) + CreepTilesPerSecond;
        w.Speed = Mathf.Min(w.Speed + (TilesPerSecondSquared * seconds), Mathf.Min(pace, brake));
        w.Position += way / distance * Mathf.Min(distance, w.Speed * tileSize * seconds);
        w.WalkPhase += seconds * 12 * w.Speed / WalkTilesPerSecond;
        if (Mathf.Abs(way.X) > 0.5f)
        {
            w.Facing = way.X > 0 ? 1 : -1;
        }
    }

    private static void Choose(Walker w)
    {
        if (w.Called)
        {
            return; // on their way to what happened, or there
        }

        var free = w.IsSubject || (!w.Moving && w.Stay <= 0);
        if (free)
        {
            w.Target = w.Wanted;
        }

        if (w.Target == w.Wanted)
        {
            w.Activity = w.WantedActivity;
        }
    }

    private static void Rest(Walker w, float hours)
    {
        if (w.Speed > 0)
        {
            w.Speed = 0;
            w.Stay = Mathf.Max(w.Stay, StayHours * (1 + Fraction(w.Id, ++w.Trips)));
        }

        w.Stay = Mathf.Max(0, w.Stay - hours);
        if (w.Called)
        {
            var arrived = w.WhenThere;
            w.WhenThere = null;
            arrived?.Invoke();
            w.Called = w.Stay > 0;
        }
    }
}
