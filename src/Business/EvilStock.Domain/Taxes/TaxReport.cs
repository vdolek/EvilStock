using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The tax report of a year: the sales of securities and of crypto-assets with their exemptions, the foreign dividends
/// and interest, the employee share grants and the rows of the return.
/// </summary>
public static class TaxReport
{
    // § 38v ZDP: an exempt income above this is notified.
    private const decimal NoticeLimit = 5_000_000;

    // Column 5 of the § 10 table: income from a source abroad.
    private const string AbroadCode = "z";

    // § 10 odst. 3 písm. a) and písm. c) bod 5 ZDP: the rewards of one kind, or the gifts of one giver, up to this in a
    // year are exempt.
    private const decimal RewardLimit = 50_000;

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
        var rewards = Rewards(input, converter, taxRate);

        warnings.AddRange(GrantRateWarnings(securities));
        warnings.AddRange(LotWarnings(input));
        warnings.AddRange(StablecoinWarnings(input, crypto));
        warnings.AddRange(ExemptStablecoinWarnings(input, crypto));
        warnings.AddRange(converter.Missing.Select(static currencyId => new TaxReportWarning(TaxReportWarningKind.MissingRate, AssetId: currencyId)));

        if (rate == TaxRateKind.Uniform && converter.Provisional(input.Year))
            warnings.Add(new TaxReportWarning(TaxReportWarningKind.ProvisionalRate));

        warnings.AddRange(securities.Sales
            .Concat(crypto.Sales)
            .Where(static sale => sale.ExemptIncome > NoticeLimit)
            .Select(static sale => new TaxReportWarning(TaxReportWarningKind.ExemptNotice, sale.TransactionId, sale.Day, sale.AccountId, sale.AssetId)));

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
            rewards,
            Filing(securities, crypto, foreign, shares, rewards, SaleAbroad(input)),
            warnings,
            securities.Tax + crypto.Tax + foreign.ToPay + shares.Tax + rewards.Tax,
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
    /// The rewards credited in the year by kind: staking of every platform together, gifts by their giver's platform.
    /// A kind or a giver over the limit is taxable in full; a reward without a price counts nothing.
    /// </summary>
    private static TaxRewards Rewards(TaxReportInput input, TaxConverter converter, decimal taxRate)
    {
        var platforms = input.Portfolios.ToDictionary(static portfolio => portfolio.PortfolioId, static portfolio => portfolio.Platform);
        var rows = input.Lots.Rewards
            .Where(reward => reward.Day.Year == input.Year)
            .Select(reward => reward.Value is { } value ? new Credited(reward.Kind, platforms[reward.PortfolioId], converter.Czk(value, reward.Day)) : null)
            .OfType<Credited>()
            .GroupBy(static credited => new Giver(credited.Kind, credited.Kind == TaxRewardKind.Staking ? null : credited.Platform))
            .OrderBy(static group => group.Key.Kind)
            .ThenBy(static group => group.Key.Platform)
            .Select(group => RewardRow(group.Key.Kind, group.ToList(), taxRate))
            .ToList();
        return new TaxRewards(rows, rows.Sum(static row => row.TaxableIncome), rows.Sum(static row => row.Tax));
    }

    private static TaxRewardRow RewardRow(TaxRewardKind kind, List<Credited> credited, decimal taxRate)
    {
        var income = credited.Sum(static reward => reward.Income);
        var exempt = income <= RewardLimit;
        var taxable = exempt ? 0 : income;
        var platforms = credited.Select(static reward => reward.Platform).Distinct().Order().ToList();

        return new TaxRewardRow(
            kind,
            platforms,
            credited.Count,
            income,
            RewardLimit,
            exempt,
            taxable,
            taxable * taxRate,
            platforms.Exists(static platform => TaxForeign.SaleAbroad(platform, isin: null)));
    }

    /// <summary>
    /// The allocation years without a chosen rate kind whose shares enter the expenses of a taxable sale, oldest first.
    /// </summary>
    private static IEnumerable<TaxReportWarning> GrantRateWarnings(TaxSection securities)
    {
        return securities.Sales
            .Where(static sale => sale.TaxableIncome > 0)
            .SelectMany(static sale => sale.Lots
                // A sale the test exempts whole is taxable only above the cap, by the cost of its exempt lots.
                .Where(lot => !lot.Exempt || sale.Status == TaxSaleStatus.ExemptTest)
                .Where(static lot => lot.UnchosenGrantYear is not null)
                .Select(lot => new GrantYear(lot.UnchosenGrantYear!.Value, sale.AssetId)))
            .Distinct()
            .OrderBy(static grant => grant.Year)
            .Select(static grant => new TaxReportWarning(TaxReportWarningKind.UnchosenGrantRate, AssetId: grant.AssetId, Year: grant.Year));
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
    /// Coins sold in the year or still held that look like stablecoins and are not on the list.
    /// </summary>
    private static IEnumerable<TaxReportWarning> StablecoinWarnings(TaxReportInput input, TaxSection crypto)
    {
        var symbols = input.Assets.ToDictionary(static asset => asset.Id, static asset => asset.Symbol);

        return crypto.Sales
            .Select(static sale => sale.AssetId)
            .Concat(input.Lots.Open
                .Where(lot => input.Assets.Any(asset => asset.Id == lot.AssetId && asset.Kind == AssetKind.Crypto))
                .Select(static lot => lot.AssetId))
            .Distinct()
            .Where(assetId => EmoneyTokens.LooksLikeOne(symbols[assetId]))
            .Select(static assetId => new TaxReportWarning(TaxReportWarningKind.UnknownStablecoin, AssetId: assetId));
    }

    /// <summary>
    /// E-money tokens the holding test exempts, which the Financial Administration has not commented on.
    /// </summary>
    private static IEnumerable<TaxReportWarning> ExemptStablecoinWarnings(TaxReportInput input, TaxSection crypto)
    {
        var symbols = input.Assets.ToDictionary(static asset => asset.Id, static asset => asset.Symbol);

        return crypto.Sales
            .Where(sale => sale.Status != TaxSaleStatus.ExemptLimit && EmoneyTokens.Contains(symbols[sale.AssetId]) && sale.Lots.Exists(static lot => lot.Exempt))
            .Select(static sale => new TaxReportWarning(TaxReportWarningKind.ExemptStablecoin, sale.TransactionId, sale.Day, sale.AccountId, sale.AssetId));
    }

    /// <summary>
    /// Whether a sale is income from a source abroad.
    /// </summary>
    private static Func<TaxSale, bool> SaleAbroad(TaxReportInput input)
    {
        var platforms = input.Portfolios.ToDictionary(static portfolio => portfolio.PortfolioId, static portfolio => portfolio.Platform);
        var isins = input.Assets.ToDictionary(static asset => asset.Id, static asset => asset.Isin);

        return sale => platforms.TryGetValue(sale.PortfolioId, out var platform)
            && TaxForeign.SaleAbroad(platform, isins.GetValueOrDefault(sale.AssetId));
    }

    private static List<TaxFilingRow> Filing(TaxSection securities, TaxSection crypto, TaxForeignIncome foreign, TaxShares shares, TaxRewards rewards, Func<TaxSale, bool> abroad)
    {
        var rows = new List<TaxFilingRow>();

        if (shares.Income > 0)
            rows.Add(FilingRows.Row(TaxFilingLine.SharesIncome, shares.Income));

        var otherIncome = Kind(rows, securities, abroad, TaxFilingLine.SecuritiesIncome, TaxFilingLine.SecuritiesExpenses, TaxFilingLine.SecuritiesDifference)
            + Kind(rows, crypto, abroad, TaxFilingLine.CryptoIncome, TaxFilingLine.CryptoExpenses, TaxFilingLine.CryptoDifference)
            + RewardKind(rows, rewards, TaxRewardKind.Staking, TaxFilingLine.StakingIncome, TaxFilingLine.StakingExpenses, TaxFilingLine.StakingDifference)
            + RewardKind(rows, rewards, TaxRewardKind.Gift, TaxFilingLine.GiftIncome, TaxFilingLine.GiftExpenses, TaxFilingLine.GiftDifference);

        if (rows.Exists(static row => row.Attachment == 2))
        {
            var expenses = rows
                .Where(static row => row.Line is TaxFilingLine.SecuritiesExpenses or TaxFilingLine.CryptoExpenses or TaxFilingLine.StakingExpenses
                    or TaxFilingLine.GiftExpenses)
                .Sum(static row => row.Value);

            rows.Add(FilingRows.Row(TaxFilingLine.OtherIncome, otherIncome));
            rows.Add(FilingRows.Row(TaxFilingLine.OtherExpenses, expenses));
            rows.Add(FilingRows.Row(TaxFilingLine.OtherBase, otherIncome - expenses));
        }

        if (foreign.Gross > 0)
        {
            rows.Add(FilingRows.Row(TaxFilingLine.ForeignIncome, foreign.Gross));
            rows.Add(FilingRows.Row(TaxFilingLine.ForeignBase, foreign.Gross));
            rows.Add(FilingRows.Row(TaxFilingLine.SeparateBase, foreign.SeparateBase));
            rows.Add(FilingRows.Row(TaxFilingLine.SeparateTax, foreign.Tax));
            rows.Add(FilingRows.Row(TaxFilingLine.CreditIncome, foreign.CreditIncome));
            rows.Add(FilingRows.Row(TaxFilingLine.TaxPaidAbroad, foreign.PaidAbroad));
            rows.Add(FilingRows.Row(TaxFilingLine.Credit, foreign.Credit));
            rows.Add(FilingRows.Row(TaxFilingLine.TaxAfterCredit, foreign.ToPay));
        }

        return rows;
    }

    /// <summary>
    /// The row of one kind of the § 10 table with its taxable income, its expenses up to the income and the difference,
    /// coded `z` where a taxable sale is income from a source abroad; answers the income in whole korunas.
    /// </summary>
    private static decimal Kind(List<TaxFilingRow> rows, TaxSection section, Func<TaxSale, bool> abroad, TaxFilingLine income, TaxFilingLine expenses, TaxFilingLine difference)
    {
        if (section.TaxableIncome <= 0)
            return 0;

        var code = section.Sales.Exists(sale => sale.TaxableIncome > 0 && abroad(sale)) ? AbroadCode : null;
        var incomeRow = FilingRows.Row(income, section.TaxableIncome) with { Code = code };
        var expensesRow = FilingRows.Row(expenses, section.ClaimableExpenses) with { Code = code };

        rows.Add(incomeRow);
        rows.Add(expensesRow);
        rows.Add(FilingRows.Row(difference, incomeRow.Value - expensesRow.Value) with { Code = code });

        return incomeRow.Value;
    }

    /// <summary>
    /// The row of one kind of rewards in the § 10 table with its taxable income, no expenses and the difference, coded
    /// `z` where a taxable reward is income from a source abroad; answers the income in whole korunas.
    /// </summary>
    private static decimal RewardKind(List<TaxFilingRow> rows, TaxRewards rewards, TaxRewardKind kind, TaxFilingLine income, TaxFilingLine expenses, TaxFilingLine difference)
    {
        var taxable = rewards.Rows.Where(row => row.Kind == kind && row.TaxableIncome > 0).ToList();

        if (taxable.Count == 0)
            return 0;

        var code = taxable.Exists(static row => row.Abroad) ? AbroadCode : null;
        var incomeRow = FilingRows.Row(income, taxable.Sum(static row => row.TaxableIncome)) with { Code = code };

        rows.Add(incomeRow);
        rows.Add(FilingRows.Row(expenses, 0) with { Code = code });
        rows.Add(FilingRows.Row(difference, incomeRow.Value) with { Code = code });

        return incomeRow.Value;
    }

    private sealed record Credited(TaxRewardKind Kind, Platform Platform, decimal Income);

    private sealed record Giver(TaxRewardKind Kind, Platform? Platform);

    private sealed record GrantYear(int Year, Guid AssetId);
}
