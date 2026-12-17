namespace EvilBrains.EvilStock.Domain.Projections;

/// <summary>
/// The steps of a projection: the end of each month after today, the last step on the last day.
/// </summary>
public static class ProjectionSteps
{
    public static IReadOnlyList<ProjectionStep> Between(DateOnly today, DateOnly to)
    {
        List<ProjectionStep> steps = [];

        for (var previous = today; previous < to;)
        {
            var next = previous.AddDays(1);
            var monthEnd = new DateOnly(next.Year, next.Month, DateTime.DaysInMonth(next.Year, next.Month));
            var day = monthEnd < to ? monthEnd : to;

            steps.Add(new ProjectionStep(day, (day.DayNumber - previous.DayNumber) / (double)monthEnd.Day));
            previous = day;
        }

        return steps;
    }
}
