namespace EvilBrains.EvilStock.Api.Contract.Stocks;

/// <summary>
/// A stock Yahoo Finance offers for a search.
/// </summary>
public sealed record StockOfferItem
{
    public required string Symbol { get; init; }

    public required string Name { get; init; }

    public string? Exchange { get; init; }
}
