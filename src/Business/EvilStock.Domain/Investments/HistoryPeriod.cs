namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The indicators of a range of days, in CZK; <c>StartValue</c> is the value on the day before <c>From</c>. The annual returns exist only for a range longer than a year; the
/// money-weighted ones only where a rate solves the flows.
/// </summary>
public sealed record HistoryPeriod(
    DateOnly From,
    DateOnly To,
    decimal StartValue,
    decimal Deposits,
    decimal Withdrawals,
    decimal Profit,
    double TimeWeightedReturn,
    double? TimeWeightedReturnAnnual,
    double? MoneyWeightedReturn,
    double? MoneyWeightedReturnAnnual);
