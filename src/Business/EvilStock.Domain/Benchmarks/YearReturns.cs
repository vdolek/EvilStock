namespace EvilBrains.EvilStock.Domain.Benchmarks;

/// <summary>
/// The returns of the calendar years of a period.
/// </summary>
public static class YearReturns
{
    /// <summary>
    /// The return of each calendar year from the returns since the day before the period, one a day in order; before
    /// the period the return is zero.
    /// </summary>
    public static IReadOnlyList<YearReturn> Calculate(IReadOnlyList<DayReturn> days)
    {
        List<YearReturn> years = [];
        var before = 0d;
        var first = 0;

        for (var index = 0; index < days.Count; index++)
        {
            var last = index == days.Count - 1 || days[index + 1].Day.Year != days[index].Day.Year;

            if (!last)
                continue;

            var end = days[index].Return;

            years.Add(new YearReturn(days[index].Day.Year, days[first].Day, days[index].Day, ((1 + end) / (1 + before)) - 1));
            before = end;
            first = index + 1;
        }

        return years;
    }
}
