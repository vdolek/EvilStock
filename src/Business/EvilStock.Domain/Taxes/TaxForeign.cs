using System.Diagnostics;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The dividends and interest of a year from foreign sources, by country, with the tax withheld and its credit.
/// </summary>
internal static class TaxForeign
{
    private const string Czechia = "CZ";

    private const decimal TaxRate = 0.15m;

    private const int CountryLength = 2;

    public static TaxForeignIncome Calculate(TaxReportInput input, TaxConverter converter, List<TaxReportWarning> warnings)
    {
        var isins = input.Assets.ToDictionary(static asset => asset.Id, static asset => asset.Isin);
        var currencies = input.Assets
            .Where(static asset => asset.Kind == AssetKind.Currency)
            .Select(static asset => asset.Id)
            .ToHashSet();
        var platforms = input.Portfolios.ToDictionary(static portfolio => portfolio.PortfolioId, static portfolio => portfolio.Platform);
        var payouts = new List<CountryPayout>();

        foreach (var transaction in input.Transactions.Where(transaction => transaction.Day.Year == input.Year && transaction.Kind is TransactionKind.Dividend or TransactionKind.Interest))
        {
            var cash = transaction.Entries.FirstOrDefault(entry => currencies.Contains(entry.AssetId));

            if (cash is null)
            {
                warnings.Add(new TaxReportWarning(TaxReportWarningKind.IncomeWithoutCash, transaction.Id, transaction.Day, AssetId: transaction.SubjectAssetId));
                continue;
            }

            var country = transaction.Kind == TransactionKind.Interest
                ? PlatformCountry(platforms[transaction.PortfolioId])
                : SourceCountry(transaction.SubjectAssetId is { } subjectId ? isins.GetValueOrDefault(subjectId) : null);

            if (string.Equals(country, Czechia, StringComparison.Ordinal))
                continue;

            if (country.Length == 0 && transaction.SubjectAssetId is not null)
                warnings.Add(new TaxReportWarning(TaxReportWarningKind.UnknownCountry, transaction.Id, transaction.Day, AssetId: transaction.SubjectAssetId));

            var net = converter.Czk(new TaxAmount(cash.AssetId, cash.Quantity), transaction.Day);

            payouts.Add(Payout(transaction, country, cash, net, converter, warnings));
        }

        var countries = payouts
            .GroupBy(static payout => payout.Country, StringComparer.Ordinal)
            .Select(static group =>
            {
                var gross = group.Sum(static payout => payout.Gross);
                var withheld = group.Sum(static payout => payout.Withheld);

                return new TaxCountry(group.Key, gross, withheld, Math.Min(withheld, gross * TaxRate));
            })
            .OrderByDescending(static country => country.Gross)
            .ToList();

        var totalGross = countries.Sum(static country => country.Gross);
        var credit = countries.Sum(static country => country.Credit);
        var tax = totalGross * TaxRate;

        return new TaxForeignIncome(totalGross, countries.Sum(static country => country.Withheld), credit, tax, Math.Max(0, tax - credit), countries);
    }

    /// <summary>
    /// The gross amount and the tax withheld of a dividend; interest and a dividend without its gross amount count their
    /// cash and nothing withheld.
    /// </summary>
    private static CountryPayout Payout(HistoryTransaction transaction, string country, HistoryEntry cash, decimal net, TaxConverter converter, List<TaxReportWarning> warnings)
    {
        if (transaction.Kind == TransactionKind.Interest)
            return new CountryPayout(country, net, 0);

        if (transaction is not { GrossAmount: { } gross, GrossAssetId: { } grossAssetId })
        {
            warnings.Add(new TaxReportWarning(TaxReportWarningKind.MissingGross, transaction.Id, transaction.Day, AssetId: transaction.SubjectAssetId));

            return new CountryPayout(country, net, 0);
        }

        var rate = converter.Czk(new TaxAmount(grossAssetId, 1), transaction.Day);

        return new CountryPayout(country, gross * rate, Withholding.Tax(gross, grossAssetId, rate, cash, net));
    }

    /// <summary>
    /// The country of the ISIN; empty where there is none.
    /// </summary>
    private static string SourceCountry(string? isin)
    {
        return isin is { Length: > CountryLength } ? isin[..CountryLength].ToUpperInvariant() : "";
    }

    /// <summary>
    /// The seat of the platform that pays the interest.
    /// </summary>
    private static string PlatformCountry(Platform platform)
    {
        return platform switch
        {
            Platform.Trading212 => "CY",
            Platform.Revolut => "LT",
            Platform.Portu or Platform.Trezor or Platform.EmployeeShares => Czechia,
            _ => throw new UnreachableException(),
        };
    }

    private sealed record CountryPayout(string Country, decimal Gross, decimal Withheld);
}
