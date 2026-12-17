namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// One asset over the selected portfolios, joined by its <c>Key</c>; the sums of its <c>Portfolios</c>. The price is
/// of one piece in CZK; the average cost is the cost of one piece, missing for cash and for no pieces.
/// </summary>
public sealed record AssetHolding(
    string Key,
    HistoryAsset Asset,
    decimal Quantity,
    decimal? Price,
    decimal? Value,
    decimal Cost,
    decimal? AverageCost,
    decimal? Unrealized,
    decimal Realized,
    decimal Income,
    decimal? Profit,
    decimal? TotalProfit,
    IReadOnlyList<PortfolioHolding> Portfolios);
