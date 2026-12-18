namespace EvilBrains.EvilStock.Domain.Investments;

/// <summary>
/// The income of one kind from one asset across the selected portfolios within the range, in CZK; interest has a row for
/// each currency, a dividend without an asset a row without one. <c>Payouts</c> counts the days with a payout,
/// <c>YieldOnCost</c> is the income of the last 12 months divided by the cost of the pieces held at the end of the range.
/// </summary>
public sealed record IncomeRow(
    string Key,
    IncomeKind Kind,
    string? AssetKey,
    HistoryAsset? Asset,
    IReadOnlyList<Guid> PortfolioIds,
    int Payouts,
    decimal WithheldTax,
    decimal Net,
    DateOnly? LastDay,
    decimal? YieldOnCost,
    decimal? Forecast);
