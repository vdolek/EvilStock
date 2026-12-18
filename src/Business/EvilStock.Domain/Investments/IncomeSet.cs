namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The income of a selection from <c>From</c> to <c>To</c> in CZK. <c>MonthCount</c> counts a cut month by its days.
/// <c>LastYear</c> is the income of the 12 months ending <c>To</c>, <c>YearChange</c> its change against the 12 months
/// before, <c>Yield</c> it divided by the average daily value of the selection over the same months. <c>Forecast</c>
/// sums the 12 months after the month of today, only for a range ending today. <c>Months</c> are the months of the range
/// followed by the months of the forecast. <c>RewardsWithoutPrice</c> counts the staking rewards of the range valued at
/// zero for want of a price.
/// </summary>
public sealed record IncomeSet(
    DateOnly From,
    DateOnly To,
    DateOnly? FirstDay,
    decimal Net,
    decimal WithheldTax,
    decimal MonthCount,
    decimal? MonthlyAverage,
    decimal LastYear,
    decimal? YearChange,
    decimal? Yield,
    decimal? Forecast,
    IReadOnlyList<IncomeMonth> Months,
    IReadOnlyList<IncomeRow> Rows,
    int RewardsWithoutPrice);
