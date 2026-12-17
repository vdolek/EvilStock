namespace EvilBrains.EvilStock.Domain.Stocks;

/// <summary>
/// A stock the search offers: its symbol, its name and the exchange it is quoted on.
/// </summary>
public sealed record StockOffer(string Symbol, string Name, string? Exchange);
