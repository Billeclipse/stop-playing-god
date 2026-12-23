namespace Spg.Core.Model;

/// <summary>
/// A parent as they were when their child grew up – what the inspector's "Raised by" line tells, long after they died.
/// </summary>
/// <param name="Name">The parent's name.</param>
/// <param name="BrokeLaws">True if they had broken a law by then.</param>
public readonly record struct Upbringer(string Name, bool BrokeLaws);
