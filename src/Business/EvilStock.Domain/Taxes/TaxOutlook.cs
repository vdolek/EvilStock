using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The outlook of the current year: the income left to each limit, the open lots that pass the time test within the
/// coming months and the employee shares after tax.
/// </summary>
public static class TaxOutlook
{
    private const int HeldYears = 3;

    private const int AheadMonths = 3;

    /// <summary>
    /// The outlook on <paramref name="today"/> beside the report of its year.
    /// </summary>
    public static TaxOutlookSet Calculate(TaxReportInput input, TaxReportSet report, DateOnly today)
    {
        var converter = new TaxConverter(input.Rates, report.Rate, input.Year);
        var crypto = input.Assets
            .Where(static asset => asset.Kind == AssetKind.Crypto)
            .Select(static asset => asset.Id)
            .ToHashSet();
        var ahead = today.AddMonths(AheadMonths);

        var lots = input.Lots.Open
            .Select(lot => Lot(lot, input.Lots.Prices, converter, crypto.Contains(lot.AssetId) ? TaxCategory.Crypto : TaxCategory.Securities))
            .Where(lot => lot.ExemptFrom > today && lot.ExemptFrom <= ahead)
            .OrderBy(static lot => lot.ExemptFrom)
            .ToList();

        return new TaxOutlookSet(Left(report.Securities), Left(report.Crypto), lots, Shares(input, report, converter, today));
    }

    private static decimal? Left(TaxSection section)
    {
        return section.Limit is { } limit ? Math.Max(0, limit - section.LimitIncome) : null;
    }

    private static TaxOutlookLot Lot(TaxLot lot, Dictionary<Guid, decimal> prices, TaxConverter converter, TaxCategory category)
    {
        decimal? value = prices.TryGetValue(lot.AssetId, out var price) ? lot.Quantity * price : null;
        decimal? cost = lot.Cost is null ? null : converter.Czk(lot.Cost, lot.Acquired);

        return new TaxOutlookLot(lot.AccountId, lot.AssetId, category, lot.Acquired, lot.Acquired.AddYears(HeldYears).AddDays(1), lot.Quantity, value, cost, value - cost);
    }

    /// <summary>
    /// Each employee shares account that was granted shares in the year or holds some; the tax of a sale today taxes
    /// the gain of the lots short of the time test at the report's rate.
    /// </summary>
    private static List<TaxOutlookShares> Shares(TaxReportInput input, TaxReportSet report, TaxConverter converter, DateOnly today)
    {
        var accounts = input.Portfolios
            .Where(static portfolio => portfolio.Platform == Platform.EmployeeShares)
            .Select(static portfolio => portfolio.AccountId)
            .Distinct();
        var shares = new List<TaxOutlookShares>();

        foreach (var accountId in accounts)
        {
            var grants = report.Shares.Grants.FindAll(grant => grant.AccountId == accountId);
            var held = input.Lots.Open.FindAll(lot => lot.AccountId == accountId);

            if (grants.Count == 0 && held.Count == 0)
                continue;

            var assetId = held.Count > 0 ? held[0].AssetId : grants[0].AssetId;
            var lots = held.ConvertAll(lot => Lot(lot, input.Lots.Prices, converter, TaxCategory.Securities));
            var value = lots.Sum(static lot => lot.Value ?? 0);
            var gain = lots
                .Where(lot => lot.ExemptFrom > today)
                .Sum(static lot => lot.Gain ?? lot.Value ?? 0);
            var saleTax = Math.Max(0, gain) * report.TaxRate;

            shares.Add(new TaxOutlookShares(
                accountId,
                assetId,
                grants.Sum(static grant => grant.Income),
                grants.Sum(static grant => grant.Quantity),
                grants.Select(static grant => grant.Rate).FirstOrDefault(static rate => rate is not null),
                grants.Sum(static grant => grant.Tax ?? 0),
                held.Sum(static lot => lot.Quantity),
                value,
                saleTax,
                value - saleTax,
                lots.Exists(static lot => lot.Value is null || lot.Cost is null)));
        }

        return shares;
    }
}
