namespace EvilBrains.EvilStock.Api.Contract.Investments;

/// <summary>
/// The selection at the end of a day, in CZK; deposits, withdrawals and the invested amount count from the first
/// transaction. <c>Outflows</c>, <c>InvestedOutflows</c>, <c>PeriodProfit</c> and <c>TimeWeightedReturn</c>, a
/// fraction, count from the period's first day.
/// </summary>
public sealed record InvestmentDayItem
{
    public required DateOnly Day { get; init; }

    public required decimal Value { get; init; }

    public required decimal Deposits { get; init; }

    public required decimal Withdrawals { get; init; }

    public required decimal Invested { get; init; }

    public required decimal Profit { get; init; }

    /// <summary>
    /// What left the selection at its value of the day: withdrawals and transfers to portfolios outside it.
    /// </summary>
    public required decimal Outflows { get; init; }

    /// <summary>
    /// The invested amount that left the selection with <see cref="Outflows"/>.
    /// </summary>
    public required decimal InvestedOutflows { get; init; }

    /// <summary>
    /// The profit since the day before the period, as the period's profit counts it.
    /// </summary>
    public required decimal PeriodProfit { get; init; }

    public required double TimeWeightedReturn { get; init; }
}
