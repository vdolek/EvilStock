namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The indicators of a range of days, in CZK. The annual returns exist only for a range longer than a year; the
/// money-weighted ones only where a rate solves the flows.
/// </summary>
public sealed record HistoryPeriod(
    DateOnly From,
    DateOnly To,
    decimal Deposits,
    decimal Withdrawals,
    decimal Profit,
    double TimeWeightedReturn,
    double? TimeWeightedReturnAnnual,
    double? MoneyWeightedReturn,
    double? MoneyWeightedReturnAnnual);
