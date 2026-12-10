namespace EvilBrains.EvilStock.Domain.Revolut;

/// <summary>
/// A change of a coin, or of a currency where <c>Currency</c>, by its symbol.
/// </summary>
public sealed record RevolutEntry(string Symbol, bool Currency, decimal Quantity);
