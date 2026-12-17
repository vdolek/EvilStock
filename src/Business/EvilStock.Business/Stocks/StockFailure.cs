namespace EvilBrains.EvilStock.Business.Stocks;

public enum StockFailure
{
    /// <summary>
    /// Yahoo Finance does not know the symbol or has no close for it.
    /// </summary>
    NotFound = 0,

    SourceUnavailable = 1,
}
