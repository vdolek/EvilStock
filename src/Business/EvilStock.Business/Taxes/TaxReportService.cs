using EvilBrains.EvilStock.Api.Contract.Taxes;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Taxes;

internal sealed class TaxReportService(ApplicationDbContext dbContext, TimeProvider clock) : ITaxReportService
{
    private const int DefaultTaxRate = 23;

    // A sale of employee shares carries its fee in a fee transaction keyed by the sale's id and this suffix.
    private const string FeeSuffix = ":fee";

    // A Trading 212 portfolio of one stock outside the pies.
    private const string StockPrefix = "stock:";

    private static readonly int[] TaxRates = [15, DefaultTaxRate];

    public async Task<TaxReportResult> GetTaxReport(int? year, TaxRateKind? rate, int? taxRate, CancellationToken token)
    {
        if (taxRate is { } percent && !TaxRates.Contains(percent))
            return TaxReportFailure.InvalidTaxRate;

        var today = PragueCalendar.Today(clock);
        var inputs = await HistoryInputs.Load(dbContext, today, token);
        var years = Years(inputs.Transactions, today);
        var reportYear = year ?? today.Year;

        if (!years.Contains(reportYear))
            return TaxReportFailure.InvalidYear;

        var accounts = await dbContext.Accounts
            .Select(static account => new AccountRow(account.Id, account.Name, account.Platform))
            .ToDictionaryAsync(static account => account.Id, token);
        var portfolios = await dbContext.Portfolios
            .Select(static portfolio => new PortfolioRow(portfolio.Id, portfolio.AccountId, portfolio.ExternalId))
            .ToListAsync(token);
        var transactions = await this.WithShareSaleFees(inputs.Transactions, token);
        var lots = TaxLots.Calculate(inputs.Assets, inputs.Prices, transactions, portfolios.ToDictionary(static portfolio => portfolio.Id, static portfolio => portfolio.AccountId), today);
        var shareRates = await this.ShareRates(reportYear, token);
        var input = new TaxReportInput(
            reportYear,
            lots,
            new TaxRates(inputs.Assets, inputs.Prices, today),
            inputs.Assets,
            transactions,
            portfolios.Select(portfolio => TaxPortfolio(portfolio, accounts[portfolio.AccountId].Platform)).ToArray(),
            shareRates);
        var assets = inputs.Assets.ToDictionary(static asset => asset.Id);
        var incomeTaxRate = (taxRate ?? DefaultTaxRate) / 100m;
        var daily = TaxReport.Calculate(input, TaxRateKind.Daily, incomeTaxRate);
        var uniform = TaxReport.Calculate(input, TaxRateKind.Uniform, incomeTaxRate);
        var better = uniform.Fallback || daily.Estimate <= uniform.Estimate ? TaxRateKind.Daily : TaxRateKind.Uniform;
        var kind = rate == TaxRateKind.Uniform && uniform.Fallback ? better : rate ?? better;
        var chosen = kind == TaxRateKind.Daily ? daily : uniform;

        return new TaxReportItem
        {
            Years = years,
            Year = reportYear,
            YearOpen = reportYear == today.Year,
            Rate = chosen.Rate,
            TaxRate = taxRate ?? DefaultTaxRate,
            RateOptions = [Option(daily, better), Option(uniform, better)],
            Securities = Section(chosen.Securities, assets, accounts),
            Crypto = Section(chosen.Crypto, assets, accounts),
            Foreign = Foreign(chosen.Foreign),
            Shares = Shares(chosen.Shares, assets, accounts),
            Rewards = Rewards(chosen.Rewards),
            Filing = chosen.Filing.Select(static row => new TaxFilingItem { Line = row.Line, Attachment = row.Attachment, Row = row.Row, Value = row.Value, Code = row.Code }).ToArray(),
            Warnings = chosen.Warnings.Select(warning => Warning(warning, assets, accounts)).ToArray(),
            Estimate = chosen.Estimate,
            Outlook = reportYear == today.Year ? Outlook(TaxOutlook.Calculate(input, chosen, today), assets, accounts) : null,
        };
    }

    /// <summary>
    /// The years from the first transaction's to the current one, newest first.
    /// </summary>
    private static List<int> Years(IReadOnlyList<HistoryTransaction> transactions, DateOnly today)
    {
        var first = transactions.Count == 0 ? today.Year : Math.Min(transactions.Min(static transaction => transaction.Day.Year), today.Year);

        return Enumerable.Range(first, today.Year - first + 1).Reverse().ToList();
    }

    private static TaxPortfolio TaxPortfolio(PortfolioRow portfolio, Platform platform)
    {
        var automatic = platform == Platform.Portu
            || (platform == Platform.Trading212 && portfolio.ExternalId is { } externalId && !externalId.StartsWith(StockPrefix, StringComparison.Ordinal));

        return new TaxPortfolio(portfolio.Id, portfolio.AccountId, platform, automatic);
    }

    private static TaxRateOption Option(TaxReportSet report, TaxRateKind better)
    {
        return new TaxRateOption
        {
            Kind = report.Rate,
            Available = !report.Fallback,
            Provisional = report.Warnings.Exists(static warning => warning.Kind == TaxReportWarningKind.ProvisionalRate),
            Estimate = report.Estimate,
            Better = report.Rate == better,
        };
    }

    private static TaxSectionItem Section(TaxSection section, Dictionary<Guid, HistoryAsset> assets, Dictionary<Guid, AccountRow> accounts)
    {
        return new TaxSectionItem
        {
            Category = section.Category,
            Income = section.Income,
            LimitIncome = section.LimitIncome,
            Limit = section.Limit,
            WithinLimit = section.WithinLimit,
            Exempt = section.Exempt,
            TaxableIncome = section.TaxableIncome,
            Expenses = section.Expenses,
            ClaimableExpenses = section.ClaimableExpenses,
            UnclaimedLoss = section.UnclaimedLoss,
            Base = section.Base,
            Tax = section.Tax,
            Sales = section.Sales.Select(sale => Sale(sale, assets[sale.AssetId], accounts[sale.AccountId])).ToArray(),
        };
    }

    private static TaxSaleItem Sale(TaxSale sale, HistoryAsset asset, AccountRow account)
    {
        return new TaxSaleItem
        {
            TransactionId = sale.TransactionId,
            Day = sale.Day,
            Kind = sale.Kind,
            AssetKey = AssetKey.Of(asset),
            Symbol = asset.ShownSymbol,
            Name = asset.Name,
            AccountId = account.Id,
            AccountName = account.Name,
            Platform = account.Platform,
            PortfolioId = sale.PortfolioId,
            Quantity = sale.Quantity,
            Income = sale.Income,
            Cost = sale.Cost,
            Fee = sale.Fee,
            Result = sale.Income - sale.Cost - sale.Fee,
            ExemptIncome = sale.ExemptIncome,
            TaxableIncome = sale.TaxableIncome,
            TaxableExpenses = sale.TaxableExpenses,
            HeldDaysMin = sale.Lots.Count == 0 ? 0 : sale.Lots.Min(static lot => lot.HeldDays),
            HeldDaysMax = sale.Lots.Count == 0 ? 0 : sale.Lots.Max(static lot => lot.HeldDays),
            Status = sale.Status,
            Lots =
            sale.Lots.Select(static lot => new TaxSaleLotItem { Acquired = lot.Acquired, Quantity = lot.Quantity, Cost = lot.Cost, HeldDays = lot.HeldDays, Exempt = lot.Exempt }).ToArray(),
        };
    }

    private static TaxForeignItem Foreign(TaxForeignIncome foreign)
    {
        return new TaxForeignItem
        {
            Gross = foreign.Gross,
            SeparateBase = foreign.SeparateBase,
            Withheld = foreign.Withheld,
            Credit = foreign.Credit,
            Tax = foreign.Tax,
            ToPay = foreign.ToPay,
            Countries =
            foreign.Countries.Select(static country => new TaxCountryItem { Country = country.Country, Gross = country.Gross, Withheld = country.Withheld, Credit = country.Credit }).ToArray(),
        };
    }

    private static TaxSharesItem Shares(TaxShares shares, Dictionary<Guid, HistoryAsset> assets, Dictionary<Guid, AccountRow> accounts)
    {
        return new TaxSharesItem
        {
            Income = shares.Income,
            Tax = shares.Tax,
            Grants = shares.Grants
                .Select(grant => new TaxShareGrantItem
                {
                    TransactionId = grant.TransactionId,
                    Day = grant.Day,
                    AccountId = grant.AccountId,
                    AccountName = accounts[grant.AccountId].Name,
                    Symbol = assets[grant.AssetId].ShownSymbol,
                    Quantity = grant.Quantity,
                    Income = grant.Income,
                    Rate = grant.Rate,
                    Tax = grant.Tax,
                })
                .ToArray(),
        };
    }

    private static TaxRewardItem[] Rewards(TaxRewards rewards)
    {
        return rewards.Rows
            .Select(static row => new TaxRewardItem
            {
                Kind = row.Kind,
                Platforms = row.Platforms,
                Count = row.Count,
                Income = row.Income,
                Limit = row.Limit,
                Exempt = row.Exempt,
                TaxableIncome = row.TaxableIncome,
                Tax = row.Tax,
            })
            .ToArray();
    }

    private static TaxOutlookItem Outlook(TaxOutlookSet outlook, Dictionary<Guid, HistoryAsset> assets, Dictionary<Guid, AccountRow> accounts)
    {
        return new TaxOutlookItem
        {
            SecuritiesLeft = outlook.SecuritiesLeft,
            CryptoLeft = outlook.CryptoLeft,
            Lots = outlook.Lots
                .Select(lot => new TaxOutlookLotItem
                {
                    Category = lot.Category,
                    AssetKey = AssetKey.Of(assets[lot.AssetId]),
                    Symbol = assets[lot.AssetId].ShownSymbol,
                    Name = assets[lot.AssetId].Name,
                    AccountId = lot.AccountId,
                    AccountName = accounts[lot.AccountId].Name,
                    Platform = accounts[lot.AccountId].Platform,
                    Acquired = lot.Acquired,
                    ExemptFrom = lot.ExemptFrom,
                    Quantity = lot.Quantity,
                    Value = lot.Value,
                    Cost = lot.Cost,
                    Gain = lot.Gain,
                })
                .ToArray(),
            Shares = outlook.Shares
                .Select(shares => new TaxOutlookSharesItem
                {
                    AccountId = shares.AccountId,
                    AccountName = accounts[shares.AccountId].Name,
                    Symbol = assets[shares.AssetId].ShownSymbol,
                    Granted = shares.Granted,
                    GrantedQuantity = shares.GrantedQuantity,
                    GrantRate = shares.GrantRate,
                    GrantTax = shares.GrantTax,
                    Held = shares.Held,
                    Value = shares.Value,
                    SaleTax = shares.SaleTax,
                    Net = shares.Net,
                    Incomplete = shares.Incomplete,
                })
                .ToArray(),
        };
    }

    private static TaxWarningItem Warning(TaxReportWarning warning, Dictionary<Guid, HistoryAsset> assets, Dictionary<Guid, AccountRow> accounts)
    {
        return new TaxWarningItem
        {
            Kind = warning.Kind,
            TransactionId = warning.TransactionId,
            Day = warning.Day,
            AccountId = warning.AccountId,
            AccountName = warning.AccountId is { } accountId ? accounts.GetValueOrDefault(accountId)?.Name : null,
            Symbol = warning.AssetId is { } assetId ? assets.GetValueOrDefault(assetId)?.ShownSymbol : null,
        };
    }

    /// <summary>
    /// The transactions with each employee share sale carrying the fee of its fee transaction: the sale's cash becomes
    /// what was received after the fee, as with the other sources.
    /// </summary>
    private async Task<List<HistoryTransaction>> WithShareSaleFees(IReadOnlyList<HistoryTransaction> transactions, CancellationToken token)
    {
        var rows = await dbContext.Transactions
            .Where(static transaction => transaction.Kind == TransactionKind.Fee && transaction.DedupeKey != null && transaction.DedupeKey.EndsWith(FeeSuffix))
            .Select(static transaction => new FeeRow(transaction.DedupeKey!, transaction.Entries.Sum(static entry => entry.Quantity)))
            .ToListAsync(token);
        var fees = new Dictionary<Guid, decimal>();

        foreach (var row in rows)
        {
            if (Guid.TryParse(row.DedupeKey[..^FeeSuffix.Length], out var saleId))
                fees[saleId] = -row.Quantity;
        }

        return transactions.Select(transaction => fees.TryGetValue(transaction.Id, out var fee) && transaction.Kind == TransactionKind.Sell ? WithFee(transaction, fee) : transaction).ToList();
    }

    private static HistoryTransaction WithFee(HistoryTransaction sale, decimal fee)
    {
        return sale with
        {
            Fee = fee,
            Entries = sale.Entries.Select(entry => entry.Quantity > 0 ? entry with { Quantity = entry.Quantity - fee } : entry).ToArray(),
        };
    }

    /// <summary>
    /// The marginal rate of the year's grants by account, for the accounts with the year's taxation set.
    /// </summary>
    private async Task<Dictionary<Guid, decimal>> ShareRates(int year, CancellationToken token)
    {
        var stored = await dbContext.ShareTaxYears
            .Where(setting => setting.Year == year)
            .ToListAsync(token);

        return stored.ToDictionary(
            static setting => setting.AccountId,
            static setting => ShareTaxRate.Marginal(new ShareTaxSetting(setting.Method, setting.IncomeTaxRate, setting.SocialRate, setting.SocialBase, setting.HealthRate, setting.HealthBase, setting.AboveSocialMaximum)));
    }

    private sealed record AccountRow(Guid Id, string Name, Platform Platform);

    private sealed record PortfolioRow(Guid Id, Guid AccountId, string? ExternalId);

    private sealed record FeeRow(string DedupeKey, decimal Quantity);
}
