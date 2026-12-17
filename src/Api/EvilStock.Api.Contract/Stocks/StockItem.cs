namespace EvilBrains.EvilStock.Api.Contract.Stocks;

/// <summary>
/// A stock verified at Yahoo Finance: quoted in a currency the evidence keeps, with its last close.
/// </summary>
public sealed record StockItem
{
    public required string Symbol { get; init; }

    public required string Name { get; init; }

    public string? Exchange { get; init; }

    public required string Currency { get; init; }

    public required decimal Price { get; init; }

    public required DateOnly PriceDay { get; init; }

    /// <summary>
    /// The portfolios that already hold the stock, by platform, account and portfolio.
    /// </summary>
    public required IReadOnlyList<StockHolderItem> HeldIn { get; init; }
}
