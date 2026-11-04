namespace Spg.Core.Model;

/// <summary>The laws a god can decree. Each is implemented by an <see cref="Spg.Core.Laws.ILawRule"/>.</summary>
public enum LawId
{
    LimitOfChildren,
    NoStealing,
    RestDay,
    Worship,
}
