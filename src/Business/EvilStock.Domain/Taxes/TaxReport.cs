using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The tax report of a year: the sales of securities and of crypto-assets with their exemptions, the foreign dividends
/// and interest, the employee share grants and the rows of the return.
/// </summary>
public static class TaxReport
{
    private const decimal ForeignTaxRate = 0.15m;

    // § 38v ZDP: exempt income above this is notified.
    private const decimal NoticeLimit = 5_000_000;

    /// <summary>
    /// The report at the rate kind and the income tax rate of the sales.
    /// </summary>
    public static TaxReportSet Calculate(TaxReportInput input, TaxRateKind rate, decimal taxRate)
    {
        var converter = new TaxConverter(input.Rates, rate, input.Year);
        var warnings = new List<TaxReportWarning>();
        var sales = new TaxSales(input, converter, taxRate);
        var securities = sales.Section(TaxCategory.Securities);
        var crypto = sales.Section(TaxCategory.Crypto);
        var foreign = TaxForeign.Calculate(input, converter, warnings);
        var shares = Shares(input, converter, warnings);

        warnings.AddRange(LotWarnings(input));
        warnings.AddRange(SaleWarnings(input, securities, crypto));
        warnings.AddRange(converter.Missing.Select(static currencyId => new TaxReportWarning(TaxReportWarningKind.MissingRate, AssetId: currencyId)));

        if (rate == TaxRateKind.Uniform && converter.Provisional(input.Year))
            warnings.Add(new TaxReportWarning(TaxReportWarningKind.ProvisionalRate));

        if (securities.Exempt + crypto.Exempt > NoticeLimit)
            warnings.Add(new TaxReportWarning(TaxReportWarningKind.ExemptNotice));

        if (!FilingRows.Known(input.Year))
            warnings.Add(new TaxReportWarning(TaxReportWarningKind.UnknownForm));

        return new TaxReportSet(
            input.Year,
            rate,
            taxRate,
            securities,
            crypto,
            foreign,
            shares,
            Filing(securities, crypto, foreign, shares),
            warnings,
            securities.Tax + crypto.Tax + foreign.ToPay + shares.Tax,
            converter.Fallback);
    }

    private static TaxShares Shares(TaxReportInput input, TaxConverter converter, List<TaxReportWarning> warnings)
    {
        var grants = new List<TaxShareGrant>();

        foreach (var grant in input.Lots.Grants.Where(grant => grant.Day.Year == input.Year))
        {
            if (grant.Value is null)
                continue;

            var income = converter.Czk(grant.Value, grant.Day);
            decimal? rate = input.ShareRates.TryGetValue(grant.AccountId, out var found) ? found : null;

            grants.Add(new TaxShareGrant(grant.TransactionId, grant.AccountId, grant.AssetId, grant.Day, grant.Quantity, income, rate, income * rate));
        }

        warnings.AddRange(grants
            .Where(static grant => grant.Rate is null)
            .Select(static grant => grant.AccountId)
            .Distinct()
            .Select(static accountId => new TaxReportWarning(TaxReportWarningKind.MissingShareRate, AccountId: accountId)));

        return new TaxShares(grants.Sum(static grant => grant.Income), grants.Sum(static grant => grant.Tax ?? 0), grants);
    }

    /// <summary>
    /// The lot warnings of transactions within the year.
    /// </summary>
    private static IEnumerable<TaxReportWarning> LotWarnings(TaxReportInput input)
    {
        return input.Lots.Warnings
            .Where(warning => warning.Day.Year == input.Year)
            .Select(static warning => new TaxReportWarning(
                warning.Kind switch
                {
                    TaxWarningKind.UnpairedInflow => TaxReportWarningKind.UnpairedInflow,
                    TaxWarningKind.UnpairedOutflow => TaxReportWarningKind.UnpairedOutflow,
                    TaxWarningKind.MissingPrice => TaxReportWarningKind.MissingPrice,
                    TaxWarningKind.MissingLots => TaxReportWarningKind.MissingLots,
                    _ => throw new System.Diagnostics.UnreachableException(),
                },
                warning.TransactionId,
                warning.Day,
                warning.AccountId,
                warning.AssetId));
    }

    /// <summary>
    /// Automatic portfolios that sold in the year, and coins that look like stablecoins and are not on the list.
    /// </summary>
    private static IEnumerable<TaxReportWarning> SaleWarnings(TaxReportInput input, TaxSection securities, TaxSection crypto)
    {
        var automatic = input.Portfolios
            .Where(static portfolio => portfolio.Automatic)
            .Select(static portfolio => portfolio.PortfolioId)
            .ToHashSet();
        var symbols = input.Assets.ToDictionary(static asset => asset.Id, static asset => asset.Symbol);

        var automaticSales = securities.Sales
            .Concat(crypto.Sales)
            .Where(sale => automatic.Contains(sale.PortfolioId))
            .Select(static sale => sale.AccountId)
            .Distinct()
            .Select(static accountId => new TaxReportWarning(TaxReportWarningKind.AutomaticSale, AccountId: accountId));

        var stablecoins = crypto.Sales
            .Select(static sale => sale.AssetId)
            .Concat(input.Lots.Open
                .Where(lot => input.Assets.Any(asset => asset.Id == lot.AssetId && asset.Kind == AssetKind.Crypto))
                .Select(static lot => lot.AssetId))
            .Distinct()
            .Where(assetId => EmoneyTokens.LooksLikeOne(symbols[assetId]))
            .Select(static assetId => new TaxReportWarning(TaxReportWarningKind.UnknownStablecoin, AssetId: assetId));

        return automaticSales.Concat(stablecoins);
    }

    private static List<TaxFilingRow> Filing(TaxSection securities, TaxSection crypto, TaxForeignIncome foreign, TaxShares shares)
    {
        var rows = new List<TaxFilingRow>();

        if (shares.Income > 0)
            rows.Add(FilingRows.Row(TaxFilingLine.SharesIncome, shares.Income));

        var otherIncome = Kind(rows, securities, TaxFilingLine.SecuritiesIncome, TaxFilingLine.SecuritiesExpenses, TaxFilingLine.SecuritiesDifference)
            + Kind(rows, crypto, TaxFilingLine.CryptoIncome, TaxFilingLine.CryptoExpenses, TaxFilingLine.CryptoDifference);

        if (rows.Exists(static row => row.Attachment == 2))
        {
            var expenses = rows
                .Where(static row => row.Line is TaxFilingLine.SecuritiesExpenses or TaxFilingLine.CryptoExpenses)
                .Sum(static row => row.Value);

            rows.Add(FilingRows.Row(TaxFilingLine.OtherIncome, otherIncome));
            rows.Add(FilingRows.Row(TaxFilingLine.OtherExpenses, expenses));
            rows.Add(FilingRows.Row(TaxFilingLine.OtherBase, otherIncome - expenses));
        }

        if (foreign.Gross > 0)
        {
            var gross = Math.Round(foreign.Gross, 0, MidpointRounding.AwayFromZero);
            var tax = Math.Round(gross * ForeignTaxRate, 0, MidpointRounding.AwayFromZero);
            var credit = Math.Round(foreign.Credit, 0, MidpointRounding.AwayFromZero);

            rows.Add(FilingRows.Row(TaxFilingLine.ForeignIncome, gross));
            rows.Add(FilingRows.Row(TaxFilingLine.ForeignBase, gross));
            rows.Add(FilingRows.Row(TaxFilingLine.SeparateBase, gross));
            rows.Add(FilingRows.Row(TaxFilingLine.SeparateTax, tax));
            rows.Add(FilingRows.Row(TaxFilingLine.CreditIncome, gross));
            rows.Add(FilingRows.Row(TaxFilingLine.TaxPaidAbroad, foreign.Withheld));
            rows.Add(FilingRows.Row(TaxFilingLine.Credit, credit));
            rows.Add(FilingRows.Row(TaxFilingLine.TaxAfterCredit, Math.Max(0, tax - credit)));
        }

        return rows;
    }

    /// <summary>
    /// The row of one kind of the § 10 table with its taxable income, its expenses up to the income and the difference;
    /// answers the income in whole korunas.
    /// </summary>
    private static decimal Kind(List<TaxFilingRow> rows, TaxSection section, TaxFilingLine income, TaxFilingLine expenses, TaxFilingLine difference)
    {
        if (section.TaxableIncome <= 0)
            return 0;

        var incomeRow = FilingRows.Row(income, section.TaxableIncome);
        var expensesRow = FilingRows.Row(expenses, Math.Min(section.Expenses, section.TaxableIncome));

        rows.Add(incomeRow);
        rows.Add(expensesRow);
        rows.Add(FilingRows.Row(difference, incomeRow.Value - expensesRow.Value));

        return incomeRow.Value;
    }
}
