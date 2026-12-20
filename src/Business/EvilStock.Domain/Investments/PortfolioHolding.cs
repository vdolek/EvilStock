namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// What one portfolio holds of one asset, in CZK: the pieces, their value, cost and unrealized profit at the end of the
/// range; the profit realized and the income received within it; <c>Profit</c> the change of the unrealized profit
/// within the range with both, a transfer across the selection counted at the value of its day in a range after the
/// selection's first day, <c>TotalProfit</c> the same since the first transaction at cost. A value and the profits that
/// need it are missing where a piece held has no price.
/// </summary>
public sealed record PortfolioHolding(
    Guid PortfolioId,
    Guid AssetId,
    decimal Quantity,
    decimal? Value,
    decimal Cost,
    decimal? Unrealized,
    decimal Realized,
    decimal Income,
    decimal? Profit,
    decimal? TotalProfit);
