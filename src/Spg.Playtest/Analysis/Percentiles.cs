namespace Spg.Playtest.Analysis;

/// <summary>
/// Median and quartiles of a set of seconds (linear interpolation between neighbours, like a spreadsheet's PERCENTILE).
/// The summary reports spreads, not only averages, because one long card should not hide the typical one.
/// </summary>
public sealed record Percentiles(int Count, double Median, double P25, double P75, double P90)
{
    /// <summary>The percentiles of <paramref name="values"/>, or null when there are none.</summary>
    public static Percentiles? Of(IEnumerable<double> values)
    {
        var sorted = values.OrderBy(v => v).ToArray();
        if (sorted.Length == 0)
        {
            return null;
        }

        return new Percentiles(sorted.Length, At(sorted, 0.5), At(sorted, 0.25), At(sorted, 0.75), At(sorted, 0.9));
    }

    /// <summary>The <paramref name="p"/>-th percentile (0–1) of an ascending array.</summary>
    public static double At(double[] sorted, double p)
    {
        if (sorted.Length == 1)
        {
            return sorted[0];
        }

        var rank = p * (sorted.Length - 1);
        var low = (int)Math.Floor(rank);
        var high = Math.Min(low + 1, sorted.Length - 1);
        return sorted[low] + ((rank - low) * (sorted[high] - sorted[low]));
    }
}
