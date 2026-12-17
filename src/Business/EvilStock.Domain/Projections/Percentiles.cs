namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// A percentile of sorted values, interpolated linearly between the ranks around it.
/// </summary>
public static class Percentiles
{
    public static double Of(ReadOnlySpan<double> sorted, double share)
    {
        var rank = share * (sorted.Length - 1);
        var lower = (int)Math.Floor(rank);
        var upper = Math.Min(lower + 1, sorted.Length - 1);

        return sorted[lower] + ((rank - lower) * (sorted[upper] - sorted[lower]));
    }
}
