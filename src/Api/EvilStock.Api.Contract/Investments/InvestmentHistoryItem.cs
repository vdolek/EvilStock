namespace EvilBrains.EvilStock.Api.Contract.Investments;

public sealed record InvestmentHistoryItem
{
    public required IReadOnlyList<InvestmentDayItem> Days { get; init; }

    public required InvestmentPeriodItem Period { get; init; }

    /// <summary>
    /// The indicators from the selection's first transaction to the last day.
    /// </summary>
    public required InvestmentPeriodItem Total { get; init; }

    /// <summary>
    /// By platform, account and name.
    /// </summary>
    public required IReadOnlyList<InvestmentPortfolioItem> Portfolios { get; init; }

    /// <summary>
    /// The requested tags by name, then the portfolios without a tag when requested; none for a selection of portfolios.
    /// </summary>
    public required IReadOnlyList<InvestmentTagItem> Tags { get; init; }

    /// <summary>
    /// What the selection held in the range with no price to value it, by symbol and portfolio.
    /// </summary>
    public required IReadOnlyList<AssetWithoutPriceItem> AssetsWithoutPrice { get; init; }

    /// <summary>
    /// What the selection holds at the last day whose newest price is over a week older than that day, by symbol.
    /// </summary>
    public required IReadOnlyList<StalePriceItem> StalePrices { get; init; }

    /// <summary>
    /// What the selection holds at the last day whose price doubled or halved in the two weeks before, by symbol.
    /// </summary>
    public required IReadOnlyList<PriceJumpItem> PriceJumps { get; init; }

    /// <summary>
    /// What came into the selection within the range, by day.
    /// </summary>
    public required IReadOnlyList<InvestmentInflowItem> Inflows { get; init; }

    /// <summary>
    /// What left the selection within the range, by day.
    /// </summary>
    public required IReadOnlyList<InvestmentOutflowItem> Outflows { get; init; }

    /// <summary>
    /// The transfers of the range counted as a deposit or a withdrawal for want of their other side.
    /// </summary>
    public required int UnpairedTransfers { get; init; }

    /// <summary>
    /// The end of the last price download that succeeded at least in part; none before one.
    /// </summary>
    public DateTime? PricesAsOf { get; init; }
}
