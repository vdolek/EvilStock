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

    private const decimal Hundred = 100;

    // ISIN prefixes of international issues, which name no state.
    private static readonly HashSet<string> InternationalPrefixes = new(["XS", "EU", "QS"], StringComparer.Ordinal);

    // A withholding this far above the treaty rate is not a rounding of the gross currency.
    private const decimal WithholdingTolerance = 1;

    // Where the payout is in another currency, a difference this small against the gross is the exchange.
    private const decimal ConversionTolerance = 0.01m;

    public static TaxForeignIncome Calculate(TaxReportInput input, TaxConverter converter, List<TaxReportWarning> warnings)
    {
        var isins = input.Assets.ToDictionary(static asset => asset.Id, static asset => asset.Isin);
        var currencies = input.Assets
            .Where(static asset => asset.Kind == AssetKind.Currency)
            .Select(static asset => asset.Id)
            .ToHashSet();
        var platforms = input.Portfolios.ToDictionary(static portfolio => portfolio.PortfolioId, static portfolio => portfolio.Platform);
        var accounts = input.Portfolios.ToDictionary(static portfolio => portfolio.PortfolioId, static portfolio => portfolio.AccountId);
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

            payouts.Add(Payout(transaction, country, cash, net, converter, warnings) with { AccountId = accounts[transaction.PortfolioId] });
        }

        var countries = payouts
            .GroupBy(static payout => payout.Country, StringComparer.Ordinal)
            .Select(static group =>
            {
                var gross = group.Sum(static payout => payout.Gross);
                var withheld = group.Sum(static payout => payout.Withheld);

                return new TaxCountry(group.Key, gross, withheld, Credit(group));
            })
            .OrderByDescending(static country => country.Gross)
            .ToList();

        warnings.AddRange(payouts
            .Where(Excessive)
            .Select(static payout => TreatyWarning(TaxReportWarningKind.ExcessWithholding, payout)));
        warnings.AddRange(payouts
            .Where(static payout => payout.Country.Length > 0 && payout.Withheld > 0 && TreatyRates.Of(payout.Country) is null)
            .Select(static payout => TreatyWarning(TaxReportWarningKind.UnverifiedTreatyRate, payout)));

        return Income(countries);
    }

    // A country without a verified treaty, or an unknown one, takes the Czech rate.
    private static decimal CapRate(string country)
    {
        return TreatyRates.Of(country) ?? TaxRate;
    }

    private static bool Excessive(CountryPayout payout)
    {
        var tolerance = payout.InGrossCurrency ? WithholdingTolerance : payout.Gross * ConversionTolerance;

        return payout.Withheld - (payout.Gross * CapRate(payout.Country)) > tolerance;
    }

    private static TaxReportWarning TreatyWarning(TaxReportWarningKind kind, CountryPayout payout)
    {
        return new TaxReportWarning(kind, payout.TransactionId, payout.Day, payout.AccountId, payout.AssetId)
        {
            Country = payout.Country.Length > 0 ? payout.Country : null,
            TreatyRate = TreatyRates.Of(payout.Country) * Hundred,
        };
    }

    /// <summary>
    /// The rows of attachment 4: the base rounded down to whole hundreds and taxed at 15 %, the tax withheld up to the
    /// treaty rate credited from the countries that withheld it, and the tax after the credit rounded up.
    /// </summary>
    private static TaxForeignIncome Income(List<TaxCountry> countries)
    {
        var gross = countries.Sum(static country => country.Gross);
        var separateBase = Math.Floor(Whole(gross) / Hundred) * Hundred;
        var tax = separateBase * TaxRate;
        var creditIncome = Whole(countries.Where(static country => country.Withheld > 0).Sum(static country => country.Gross));
        var paidAbroad = Whole(countries.Sum(static country => country.Credit));
        var credit = Math.Min(Math.Min(paidAbroad, Whole(creditIncome * TaxRate)), tax);
        var toPay = Math.Ceiling(Math.Max(0, tax - credit));

        return new TaxForeignIncome(gross, separateBase, tax, creditIncome, paidAbroad, credit, toPay, countries.Sum(static country => country.Withheld), countries);
    }

    /// <summary>
    /// The tax withheld up to the treaty rate; without a known country, capped for each asset on its own.
    /// </summary>
    private static decimal Credit(IGrouping<string, CountryPayout> country)
    {
        return country.Key.Length > 0
            ? Cap([.. country])
            : country.GroupBy(static payout => payout.AssetId).Sum(static asset => Cap([.. asset]));
    }

    private static decimal Cap(List<CountryPayout> payouts)
    {
        var gross = payouts.Sum(static payout => payout.Gross);

        return Math.Min(payouts.Sum(static payout => payout.Withheld), gross * CapRate(payouts[0].Country));
    }

    private static decimal Whole(decimal value)
    {
        return Math.Round(value, 0, MidpointRounding.AwayFromZero);
    }

    /// <summary>
    /// The gross amount and the tax withheld of a dividend; interest and a dividend without its gross amount count their
    /// cash and nothing withheld.
    /// </summary>
    private static CountryPayout Payout(HistoryTransaction transaction, string country, HistoryEntry cash, decimal net, TaxConverter converter, List<TaxReportWarning> warnings)
    {
        if (transaction.Kind == TransactionKind.Interest)
            return new CountryPayout(country, net, 0, transaction.Id, transaction.Day, transaction.SubjectAssetId, InGrossCurrency: false);

        if (transaction is not { GrossAmount: { } gross, GrossAssetId: { } grossAssetId })
        {
            warnings.Add(new TaxReportWarning(TaxReportWarningKind.MissingGross, transaction.Id, transaction.Day, AssetId: transaction.SubjectAssetId));

            return new CountryPayout(country, net, 0, transaction.Id, transaction.Day, transaction.SubjectAssetId, InGrossCurrency: false);
        }

        var rate = converter.Czk(new TaxAmount(grossAssetId, 1), transaction.Day);

        return new CountryPayout(
            country,
            gross * rate,
            Withheld(gross, grossAssetId, rate, cash, transaction.Day, converter),
            transaction.Id,
            transaction.Day,
            transaction.SubjectAssetId,
            cash.AssetId == grossAssetId);
    }

    /// <summary>
    /// The tax withheld in korunas at <paramref name="rate"/>. Its share of the gross is taken at the daily rates, so a
    /// payout in another currency holds no difference between the uniform rate and the day's.
    /// </summary>
    private static decimal Withheld(decimal gross, Guid grossAssetId, decimal rate, HistoryEntry cash, DateOnly day, TaxConverter converter)
    {
        if (cash.AssetId == grossAssetId)
            return (gross - cash.Quantity) * rate;

        var daily = converter.DailyCzk(new TaxAmount(grossAssetId, 1), day);
        var net = converter.DailyCzk(new TaxAmount(cash.AssetId, cash.Quantity), day);

        if (daily is null or 0 || net is null)
            return 0;

        return Withholding.Tax(gross, grossAssetId, daily.Value, cash, net.Value) / daily.Value * rate;
    }

    /// <summary>
    /// Whether a sale is income from a source abroad: the platform is seated abroad, or an employee share has no Czech ISIN.
    /// </summary>
    public static bool SaleAbroad(Platform platform, string? isin)
    {
        var country = platform == Platform.EmployeeShares ? SourceCountry(isin) : PlatformCountry(platform);

        return !string.Equals(country, Czechia, StringComparison.Ordinal);
    }

    /// <summary>
    /// The country of the ISIN; empty where there is none or the ISIN is international.
    /// </summary>
    private static string SourceCountry(string? isin)
    {
        if (isin is not { Length: > CountryLength })
            return "";

        var prefix = isin[..CountryLength].ToUpperInvariant();

        return InternationalPrefixes.Contains(prefix) ? "" : prefix;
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

    /// <summary>
    /// A payout of a country; `InGrossCurrency` where its cash is in the currency of its gross amount, so that what is
    /// withheld holds no conversion.
    /// </summary>
    private sealed record CountryPayout(string Country, decimal Gross, decimal Withheld, Guid TransactionId, DateOnly Day, Guid? AssetId, bool InGrossCurrency)
    {
        public Guid AccountId { get; init; }
    }
}
