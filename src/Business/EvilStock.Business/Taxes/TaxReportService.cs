using EvilBrains.EvilStock.Api.Contract.Taxes;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Taxes;

internal sealed class TaxReportService(ApplicationDbContext dbContext, IUserContext userContext, TimeProvider clock) : ITaxReportService
{
    private const int DefaultTaxRate = 23;

    private static readonly int[] TaxRates = [15, DefaultTaxRate];

    public async Task<TaxReportResult> GetTaxReport(int? year, TaxRateKind? rate, int? taxRate, CancellationToken token)
    {
        if (taxRate is { } percent && !TaxRates.Contains(percent))
            return TaxReportFailure.InvalidTaxRate;

        var today = PragueCalendar.Today(clock);
        var data = await TaxData.Load(dbContext, today, token);
        var years = Years(data.Transactions.Count == 0 ? null : data.Transactions.Min(static transaction => transaction.Day), today);
        var reportYear = year ?? today.Year;

        if (!years.Contains(reportYear))
            return TaxReportFailure.InvalidYear;

        var accounts = data.Accounts;
        var assets = data.Assets.ToDictionary(static asset => asset.Id);
        var incomeTaxRate = (taxRate ?? DefaultTaxRate) / 100m;
        var input = data.Input(reportYear, incomeTaxRate);
        var comparison = TaxRateChoices.Compare(input, incomeTaxRate);
        TaxRateKind? stored = data.ChosenRates.TryGetValue(reportYear, out var found) ? found : null;
        var chosen = comparison.Kind(rate ?? stored) == TaxRateKind.Daily ? comparison.Daily : comparison.Uniform;

        return new TaxReportItem
        {
            Years = years,
            Year = reportYear,
            YearOpen = reportYear == today.Year,
            Rate = chosen.Rate,
            TaxRate = taxRate ?? DefaultTaxRate,
            RateOptions = [Option(comparison.Daily, comparison.Better), Option(comparison.Uniform, comparison.Better)],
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

    public async Task<TaxReportFailure?> ChooseRate(int year, TaxRateKind rate, CancellationToken token)
    {
        var days = await dbContext.Transactions
            .Select(static transaction => (DateOnly?)transaction.Day)
            .MinAsync(token);

        if (!Years(days, PragueCalendar.Today(clock)).Contains(year))
            return TaxReportFailure.InvalidYear;

        var userId = userContext.UserId;

        // One statement, so two choices at once leave the later one instead of a failure.
        await dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "TaxYearRates" ("UserId", "Year", "Kind") VALUES ({userId}, {year}, {rate})
            ON CONFLICT ("UserId", "Year") DO UPDATE SET "Kind" = excluded."Kind"
            """,
            token);

        return null;
    }

    /// <summary>
    /// The years from the first transaction's to the current one, newest first.
    /// </summary>
    private static List<int> Years(DateOnly? firstDay, DateOnly today)
    {
        var first = Math.Min(firstDay?.Year ?? today.Year, today.Year);

        return Enumerable.Range(first, today.Year - first + 1).Reverse().ToList();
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

    private static TaxSectionItem Section(TaxSection section, Dictionary<Guid, HistoryAsset> assets, IReadOnlyDictionary<Guid, TaxAccount> accounts)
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

    private static TaxSaleItem Sale(TaxSale sale, HistoryAsset asset, TaxAccount account)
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

    private static TaxSharesItem Shares(TaxShares shares, Dictionary<Guid, HistoryAsset> assets, IReadOnlyDictionary<Guid, TaxAccount> accounts)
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

    private static TaxOutlookItem Outlook(TaxOutlookSet outlook, Dictionary<Guid, HistoryAsset> assets, IReadOnlyDictionary<Guid, TaxAccount> accounts)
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

    private static TaxWarningItem Warning(TaxReportWarning warning, Dictionary<Guid, HistoryAsset> assets, IReadOnlyDictionary<Guid, TaxAccount> accounts)
    {
        return new TaxWarningItem
        {
            Kind = warning.Kind,
            TransactionId = warning.TransactionId,
            Day = warning.Day,
            AccountId = warning.AccountId,
            AccountName = warning.AccountId is { } accountId ? accounts.GetValueOrDefault(accountId)?.Name : null,
            Symbol = warning.AssetId is { } assetId ? assets.GetValueOrDefault(assetId)?.ShownSymbol : null,
            Year = warning.Year,
            Country = warning.Country,
            TreatyRate = warning.TreatyRate,
        };
    }
}
