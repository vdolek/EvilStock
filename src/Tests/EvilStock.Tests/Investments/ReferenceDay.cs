namespace EvilBrains.EvilStock.Tests.Investments;

/// <summary>
/// A day of a <see cref="ReferenceSelection"/>.
/// </summary>
internal sealed record ReferenceDay(DateOnly Day, decimal Value, decimal Invested, decimal Deposits, decimal Withdrawals, decimal PeriodProfit, double TimeWeightedReturn);
