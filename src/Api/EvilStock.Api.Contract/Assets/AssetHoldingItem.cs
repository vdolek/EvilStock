using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Assets;

/// <summary>
/// One asset over the selected portfolios, in CZK: its state at the last day, and its realized profit, income and
/// profit within the range. A value and the profits that need it are missing where a piece held has no price; a cost,
/// an average cost and an unrealized profit are missing for cash.
/// </summary>
public sealed record AssetHoldingItem
{
    /// <summary>
    /// What joins the asset across sources; the address of its detail.
    /// </summary>
    public required string Key { get; init; }

    public required string Name { get; init; }

    public required string Symbol { get; init; }

    public required AssetKind Kind { get; init; }

    /// <summary>
    /// The symbol of the currency the asset is quoted in, of cash its own, <c>Crypto</c> for a coin; none for an asset
    /// quoted in no currency.
    /// </summary>
    public string? Currency { get; init; }

    public string? Isin { get; init; }

    public required decimal Quantity { get; init; }

    /// <summary>
    /// Of one piece.
    /// </summary>
    public decimal? Price { get; init; }

    public decimal? Value { get; init; }

    public decimal? Cost { get; init; }

    /// <summary>
    /// The cost of one piece.
    /// </summary>
    public decimal? AverageCost { get; init; }

    public decimal? Unrealized { get; init; }

    public required decimal Realized { get; init; }

    public required decimal Income { get; init; }

    /// <summary>
    /// The change of the unrealized profit within the range, with the realized profit and the income.
    /// </summary>
    public decimal? Profit { get; init; }

    /// <summary>
    /// The same since the first transaction.
    /// </summary>
    public decimal? TotalProfit { get; init; }

    /// <summary>
    /// By platform, account and name.
    /// </summary>
    public required IReadOnlyList<AssetPortfolioItem> Portfolios { get; init; }
}
