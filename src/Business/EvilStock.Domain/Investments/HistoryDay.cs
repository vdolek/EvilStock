namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The selection at the end of one day, in CZK; deposits, withdrawals and the invested amount since the first
/// transaction. <c>Outflows</c> is what left the selection since the period's first day at its value of the day,
/// <c>InvestedOutflows</c> the invested amount that left with it, <c>PeriodProfit</c> the profit and
/// <c>TimeWeightedReturn</c> the return since then.
/// </summary>
public sealed record HistoryDay(
    DateOnly Day,
    decimal Value,
    decimal Deposits,
    decimal Withdrawals,
    decimal Invested,
    decimal Profit,
    decimal Outflows,
    decimal InvestedOutflows,
    decimal PeriodProfit,
    double TimeWeightedReturn);
