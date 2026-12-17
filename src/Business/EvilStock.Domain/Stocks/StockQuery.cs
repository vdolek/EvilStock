namespace EvilBrains.EvilStock.Domain.Stocks;

/// <summary>
/// The length of a search for a stock by name or symbol.
/// </summary>
public static class StockQuery
{
    public const int MinLength = 2;

    public const int MaxLength = 64;
}
