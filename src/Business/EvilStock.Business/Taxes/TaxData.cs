using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Taxes;

/// <summary>
/// What the taxes of every year of the user are calculated from.
/// </summary>
internal sealed record TaxData(
    IReadOnlyList<HistoryAsset> Assets,
    IReadOnlyList<HistoryTransaction> Transactions,
    TaxLotSet Lots,
    TaxRates Rates,
    IReadOnlyDictionary<Guid, TaxAccount> Accounts,
    IReadOnlyList<TaxPortfolio> Portfolios,
    IReadOnlyDictionary<int, Dictionary<Guid, decimal>> ShareRates,
    IReadOnlyDictionary<int, TaxRateKind> ChosenRates)
{
    // A sale of employee shares carries its fee in a fee transaction keyed by the sale's id and this suffix.
    private const string FeeSuffix = ":fee";

    public static async Task<TaxData> Load(ApplicationDbContext dbContext, DateOnly today, CancellationToken token)
    {
        var inputs = await HistoryInputs.Load(dbContext, today, token);
        var accounts = await dbContext.Accounts
            .Select(static account => new TaxAccount(account.Id, account.Name, account.Platform))
            .ToDictionaryAsync(static account => account.Id, token);
        var portfolios = await dbContext.Portfolios
            .Select(static portfolio => new PortfolioRow(portfolio.Id, portfolio.AccountId))
            .ToListAsync(token);
        var transactions = await WithShareSaleFees(dbContext, inputs.Transactions, token);
        var lots = TaxLots.Calculate(inputs.Assets, inputs.Prices, transactions, portfolios.ToDictionary(static portfolio => portfolio.Id, static portfolio => portfolio.AccountId), today);
        var chosen = await dbContext.TaxYearRates.ToDictionaryAsync(static rate => rate.Year, static rate => rate.Kind, token);

        return new TaxData(
            inputs.Assets,
            transactions,
            lots,
            new TaxRates(inputs.Assets, inputs.Prices, today),
            accounts,
            portfolios.Select(portfolio => new TaxPortfolio(portfolio.Id, portfolio.AccountId, accounts[portfolio.AccountId].Platform)).ToArray(),
            await LoadShareRates(dbContext, token),
            chosen);
    }

    /// <summary>
    /// The input of the year's report, with the rates the earlier allocation years convert their shares' cost by.
    /// </summary>
    public TaxReportInput Input(int year, decimal taxRate)
    {
        var input = new TaxReportInput(year, this.Lots, this.Rates, this.Assets, this.Transactions, this.Portfolios, this.SharesOf(year));

        return input with { GrantRates = TaxRateChoices.GrantRates(input, this.ChosenRates, this.SharesOf, taxRate) };
    }

    /// <summary>
    /// The marginal rate of the year's grants by account, for the accounts with the year's taxation set.
    /// </summary>
    private IReadOnlyDictionary<Guid, decimal> SharesOf(int year)
    {
        return this.ShareRates.GetValueOrDefault(year) ?? [];
    }

    private static async Task<Dictionary<int, Dictionary<Guid, decimal>>> LoadShareRates(ApplicationDbContext dbContext, CancellationToken token)
    {
        var stored = await dbContext.ShareTaxYears.ToListAsync(token);

        return stored
            .GroupBy(static setting => setting.Year)
            .ToDictionary(
                static group => group.Key,
                static group => group.ToDictionary(
                    static setting => setting.AccountId,
                    static setting => ShareTaxRate.Marginal(new ShareTaxSetting(setting.Method, setting.IncomeTaxRate, setting.SocialRate, setting.SocialBase, setting.HealthRate, setting.HealthBase, setting.AboveSocialMaximum))));
    }

    /// <summary>
    /// The transactions with each employee share sale carrying the fee of its fee transaction: the sale's cash becomes
    /// what was received after the fee, as with the other sources.
    /// </summary>
    private static async Task<List<HistoryTransaction>> WithShareSaleFees(ApplicationDbContext dbContext, IReadOnlyList<HistoryTransaction> transactions, CancellationToken token)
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

    private sealed record PortfolioRow(Guid Id, Guid AccountId);

    private sealed record FeeRow(string DedupeKey, decimal Quantity);
}
