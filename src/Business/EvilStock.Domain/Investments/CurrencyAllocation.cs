namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The value of a selection split by currency and the profit of each currency part.
/// </summary>
public sealed record CurrencyAllocation(AllocationSet Allocation, CurrencyEffect Effect);
