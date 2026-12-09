namespace EvilBrains.EvilStock.Domain.Trading212;

/// <summary>
/// A change of an instrument's pieces, or with no <c>Ticker</c> of the cash in <c>Currency</c>.
/// </summary>
public sealed record PlannedEntry(string? Ticker, string? Currency, decimal Quantity);
