namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// A transaction, a price and today belong to the calendar day in Prague.
/// </summary>
public static class PragueCalendar
{
    private static readonly TimeZoneInfo Prague = TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague");

    public static DateOnly Today(TimeProvider clock)
    {
        return Day(clock.GetUtcNow());
    }

    public static DateOnly Day(DateTimeOffset moment)
    {
        var local = TimeZoneInfo.ConvertTime(moment, Prague);

        return DateOnly.FromDateTime(local.DateTime);
    }
}
