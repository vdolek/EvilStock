namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// What entered and left the selection, in CZK at the day's prices, the invested amount that left with the outflow,
/// and the net flow the period profit counts: a paired transfer without a price at its cost.
/// </summary>
internal readonly record struct Flows(decimal Inflow, decimal Outflow, decimal InvestedOutflow, decimal Counted);
