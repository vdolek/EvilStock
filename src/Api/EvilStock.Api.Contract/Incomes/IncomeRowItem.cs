using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Api.Contract.Incomes;

/// <summary>
/// The income of one kind from one asset across the selected portfolios within the range, in CZK; interest has a row for
/// each currency, a correction of the tax without an asset a row without one.
/// </summary>
public sealed record IncomeRowItem
{
    public required string Key { get; init; }

    public required IncomeKind Kind { get; init; }

    /// <summary>
    /// What joins the asset across sources; the address of its detail.
    /// </summary>
    public string? AssetKey { get; init; }

    public AssetKind? AssetKind { get; init; }

    public string? Name { get; init; }

    public string? Symbol { get; init; }

    /// <summary>
    /// The portfolios with a payout in the range, by platform, account and name.
    /// </summary>
    public required IReadOnlyList<IncomePortfolioItem> Portfolios { get; init; }

    /// <summary>
    /// The days with a payout.
    /// </summary>
    public required int Payouts { get; init; }

    public required decimal WithheldTax { get; init; }

    public required decimal Net { get; init; }

    public DateOnly? LastDay { get; init; }

    /// <summary>
    /// The income of the last 12 months divided by the cost of the pieces held, as a ratio; none for interest.
    /// </summary>
    public decimal? YieldOnCost { get; init; }

    /// <summary>
    /// The income of the 12 months after the month of today; only for a range ending today.
    /// </summary>
    public decimal? Forecast { get; init; }
}
