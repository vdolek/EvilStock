using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// What a tax report of a year is calculated from; <c>ShareRates</c> holds the marginal rate of the year's grants by
/// account and <c>GrantRates</c> the rate of the earlier allocation years.
/// </summary>
public sealed record TaxReportInput(
    int Year,
    TaxLotSet Lots,
    TaxRates Rates,
    IReadOnlyList<HistoryAsset> Assets,
    IReadOnlyList<HistoryTransaction> Transactions,
    IReadOnlyList<TaxPortfolio> Portfolios,
    IReadOnlyDictionary<Guid, decimal> ShareRates)
{
    public IReadOnlyDictionary<int, TaxGrantRate> GrantRates { get; init; } = new Dictionary<int, TaxGrantRate>();

    /// <summary>
    /// The rate that converts the cost of a lot in place of the report's; none for a lot other than of shares granted
    /// in an earlier year.
    /// </summary>
    public TaxGrantRate? GrantRate(TaxLot lot)
    {
        return lot.Granted && lot.Acquired.Year < this.Year ? this.GrantRates.GetValueOrDefault(lot.Acquired.Year) : null;
    }
}
