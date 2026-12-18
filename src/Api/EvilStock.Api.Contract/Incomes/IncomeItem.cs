namespace EvilBrains.EvilStock.Api.Contract.Incomes;

/// <summary>
/// The dividends, interest and staking rewards of the selection from <c>From</c> to <c>To</c>, in CZK.
/// </summary>
public sealed record IncomeItem
{
    public required DateOnly From { get; init; }

    public required DateOnly To { get; init; }

    /// <summary>
    /// The day of the selection's first transaction; none without one.
    /// </summary>
    public DateOnly? FirstDay { get; init; }

    public required decimal Net { get; init; }

    public required decimal WithheldTax { get; init; }

    /// <summary>
    /// The months of the range, a cut month counted by its days.
    /// </summary>
    public required decimal MonthCount { get; init; }

    public decimal? MonthlyAverage { get; init; }

    /// <summary>
    /// The income of the 12 months ending <c>To</c>.
    /// </summary>
    public required decimal LastYear { get; init; }

    /// <summary>
    /// The change of the last 12 months against the 12 months before, as a ratio; none for a selection younger than
    /// 24 months.
    /// </summary>
    public decimal? YearChange { get; init; }

    /// <summary>
    /// The income of the last 12 months divided by the average daily value of the selection; none for a selection
    /// younger than 12 months.
    /// </summary>
    public decimal? Yield { get; init; }

    /// <summary>
    /// The income of the 12 months after the month of today; only for a range ending today.
    /// </summary>
    public decimal? Forecast { get; init; }

    /// <summary>
    /// The months of the range, then the months of the forecast.
    /// </summary>
    public required IReadOnlyList<IncomeMonthItem> Months { get; init; }

    /// <summary>
    /// By the income, highest first.
    /// </summary>
    public required IReadOnlyList<IncomeRowItem> Rows { get; init; }

    /// <summary>
    /// The staking rewards of the range valued at zero for want of a price.
    /// </summary>
    public required int RewardsWithoutPrice { get; init; }
}
