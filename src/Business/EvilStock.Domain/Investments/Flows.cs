namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// What entered and left the selection, in CZK at the day's prices.
/// </summary>
internal readonly record struct Flows(decimal Inflow, decimal Outflow);
