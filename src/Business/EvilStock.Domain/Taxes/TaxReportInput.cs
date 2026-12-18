using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// What a tax report of a year is calculated from; <c>ShareRates</c> holds the marginal rate of the year's grants by
/// account.
/// </summary>
public sealed record TaxReportInput(
    int Year,
    TaxLotSet Lots,
    TaxRates Rates,
    IReadOnlyList<HistoryAsset> Assets,
    IReadOnlyList<HistoryTransaction> Transactions,
    IReadOnlyList<TaxPortfolio> Portfolios,
    IReadOnlyDictionary<Guid, decimal> ShareRates);
