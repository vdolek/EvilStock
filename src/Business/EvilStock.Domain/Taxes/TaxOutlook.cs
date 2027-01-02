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
        var assets = input.Assets.ToDictionary(static asset => asset.Id);
        var ahead = today.AddMonths(AheadMonths);

        var lots = input.Lots.Open
            .Where(lot => !Emoney(assets[lot.AssetId]))
            .Select(lot => Lot(lot, input, converter, assets[lot.AssetId].Kind == AssetKind.Crypto ? TaxCategory.Crypto : TaxCategory.Securities))
            .Where(lot => lot.ExemptFrom > today && lot.ExemptFrom <= ahead)
            .GroupBy(static lot => new LotKey(lot.AccountId, lot.AssetId, lot.Acquired))
            .Select(static group => Merge([.. group]))
            .OrderBy(static lot => lot.ExemptFrom)
            .ToList();

        return new TaxOutlookSet(Left(report.Securities), Left(report.Crypto), lots, Shares(input, report, converter, today));
    }

    /// <summary>
    /// The lots of one asset bought on one day in one account as one: the pieces, the value, the cost and the gain
    /// summed, each unknown when one lot lacks it, and the gain of the sums.
    /// </summary>
    private static TaxOutlookLot Merge(List<TaxOutlookLot> lots)
    {
        var value = Sum(lots, static lot => lot.Value);
        var cost = Sum(lots, static lot => lot.Cost);

        return lots[0] with
        {
            Quantity = lots.Sum(static lot => lot.Quantity),
            Value = value,
            Cost = cost,
            Gain = value - cost,
        };
    }

    private static decimal? Sum(List<TaxOutlookLot> lots, Func<TaxOutlookLot, decimal?> part)
    {
        return lots.TrueForAll(lot => part(lot) is not null) ? lots.Sum(lot => part(lot)!.Value) : null;
    }

    private static bool Emoney(HistoryAsset asset)
    {
        return asset.Kind == AssetKind.Crypto && EmoneyTokens.Contains(asset.Symbol);
    }

    private static decimal? Left(TaxSection section)
    {
        return section.Limit is { } limit ? Math.Max(0, limit - section.LimitIncome) : null;
    }

    private static TaxOutlookLot Lot(TaxLot lot, TaxReportInput input, TaxConverter converter, TaxCategory category)
    {
        var prices = input.Lots.Prices;
        var grant = input.GrantRate(lot);
        decimal? value = prices.TryGetValue(lot.AssetId, out var price) ? lot.Quantity * price : null;
        var cost = lot.Cost is null ? null : converter.CzkOrNone(lot.Cost, lot.Acquired, grant?.Kind);

        return new TaxOutlookLot(lot.AccountId, lot.AssetId, category, lot.Acquired, lot.Acquired.AddYears(HeldYears).AddDays(1), lot.Quantity, value, cost, value - cost);
    }

    /// <summary>
    /// Each employee shares account that was granted shares in the year or holds some. The tax of a sale today is what
    /// the year's securities tax grows by when the account sells everything at today's value, with the limit and the
    /// time test of the year's other sales.
    /// </summary>
    private static List<TaxOutlookShares> Shares(TaxReportInput input, TaxReportSet report, TaxConverter converter, DateOnly today)
    {
        var portfolios = input.Portfolios
            .Where(static portfolio => portfolio.Platform == Platform.EmployeeShares)
            .GroupBy(static portfolio => portfolio.AccountId);
        var koruna = input.Assets.First(static asset => asset.Kind == AssetKind.Currency && asset.QuoteAssetId is null).Id;
        var shares = new List<TaxOutlookShares>();

        foreach (var account in portfolios)
        {
            var accountId = account.Key;
            var grants = report.Shares.Grants.FindAll(grant => grant.AccountId == accountId);
            var held = input.Lots.Open.FindAll(lot => lot.AccountId == accountId);

            if (grants.Count == 0 && held.Count == 0)
                continue;

            var assetId = held.Count > 0 ? held[0].AssetId : grants[0].AssetId;
            var lots = held.ConvertAll(lot => Lot(lot, input, converter, TaxCategory.Securities));
            var value = lots.Sum(static lot => lot.Value ?? 0);
            var saleTax = held.Count == 0 ? 0 : SaleTax(input, report, held, value, account.First().PortfolioId, koruna, today);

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

    private static decimal SaleTax(TaxReportInput input, TaxReportSet report, List<TaxLot> held, decimal value, Guid portfolioId, Guid koruna, DateOnly today)
    {
        var sale = new TaxDisposal(
            Guid.CreateVersion7(),
            portfolioId,
            held[0].AccountId,
            today,
            TaxDisposalKind.Sale,
            held[0].AssetId,
            held.Sum(static lot => lot.Quantity),
            new TaxAmount(koruna, value),
            Fee: null,
            held);
        var sold = input with { Lots = input.Lots with { Disposals = [.. input.Lots.Disposals, sale] } };
        var after = TaxReport.Calculate(sold, report.Rate, report.TaxRate);

        return Math.Max(0, after.Securities.Tax - report.Securities.Tax);
    }

    private sealed record LotKey(Guid AccountId, Guid AssetId, DateOnly Acquired);
}
