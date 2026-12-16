namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// What entered and left the selection, in CZK at the day's prices, and the invested amount that left with the outflow.
/// </summary>
internal readonly record struct Flows(decimal Inflow, decimal Outflow, decimal InvestedOutflow);
