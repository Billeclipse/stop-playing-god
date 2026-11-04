namespace Spg.Core.Config;

/// <summary>How every run begins: the First Two, one house and a little food.</summary>
public sealed record StartConfig
{
    public required int AgeYears { get; init; }

    public required double Food { get; init; }

    public required double Hunger { get; init; }

    public required double Energy { get; init; }

    public required double Happiness { get; init; }
}
