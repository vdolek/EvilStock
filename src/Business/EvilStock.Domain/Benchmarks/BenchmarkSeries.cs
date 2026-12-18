namespace EvilBrains.EvilStock.Domain.Benchmarks;

/// <summary>
/// The level of a benchmark in CZK on each day from <c>First</c>; none on a day before its data.
/// </summary>
public sealed record BenchmarkSeries(DateOnly First, IReadOnlyList<double?> Levels)
{
    /// <summary>
    /// The level of the <paramref name="day"/>; none outside the series or before the data.
    /// </summary>
    public double? Level(DateOnly day)
    {
        var index = day.DayNumber - this.First.DayNumber;

        return index >= 0 && index < this.Levels.Count ? this.Levels[index] : null;
    }

    /// <summary>
    /// The first day with a level; none without data.
    /// </summary>
    public DateOnly? FirstLevelDay()
    {
        for (var index = 0; index < this.Levels.Count; index++)
        {
            if (this.Levels[index] is not null)
                return this.First.AddDays(index);
        }

        return null;
    }
}
