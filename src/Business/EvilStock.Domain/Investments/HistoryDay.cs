namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The selection at the end of one day, in CZK; deposits, withdrawals and the invested amount since the first transaction.
/// </summary>
public sealed record HistoryDay(DateOnly Day, decimal Value, decimal Deposits, decimal Withdrawals, decimal Invested, decimal Profit);
