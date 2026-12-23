namespace Spg.Core.Model;

/// <summary>One friend telling another, and the listener was moved by it: the path a "…" balloon takes on the map.</summary>
public readonly record struct Telling(int TellerId, int ListenerId);
