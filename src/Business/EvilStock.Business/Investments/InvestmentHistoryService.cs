using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Investments;

internal sealed class InvestmentHistoryService(ApplicationDbContext dbContext, TimeProvider clock) : IInvestmentHistoryService
{
    public static readonly DateOnly FirstDay = new(2000, 1, 1);

    public async Task<InvestmentHistoryResult> GetInvestmentHistory(IReadOnlyList<Guid>? portfolioIds, DateOnly? from, DateOnly? to, CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var lastDay = to ?? today;

        if (from < FirstDay || lastDay > today)
            return InvestmentHistoryFailure.OutOfRange;

        if (from > lastDay)
            return InvestmentHistoryFailure.FromAfterTo;

        var selection = portfolioIds is { Count: > 0 }
            ? [.. portfolioIds]
            : await dbContext.Portfolios
                .Select(static portfolio => portfolio.Id)
                .ToHashSetAsync(token);

        var assets = await dbContext.Assets
            .Select(static asset => new { asset.Id, asset.Kind, asset.QuoteAssetId, asset.Symbol })
            .ToListAsync(token);

        var prices = await dbContext.Prices
            .Where(price => price.Day <= lastDay)
            .Select(static price => new HistoryPrice(price.AssetId, price.Day, price.Close))
            .ToListAsync(token);

        var transactions = await dbContext.Transactions
            .Where(transaction => transaction.Day <= lastDay)
            .Select(static transaction => new { transaction.Id, transaction.PortfolioId, transaction.Day, transaction.Kind, transaction.TransferOutTransactionId })
            .ToListAsync(token);

        var entries = await dbContext.Entries
            .Where(entry => entry.Transaction!.Day <= lastDay)
            .Select(static entry => new { entry.TransactionId, Entry = new HistoryEntry(entry.AssetId, entry.Quantity) })
            .ToListAsync(token);

        var entriesByTransaction = entries.ToLookup(static entry => entry.TransactionId, static entry => entry.Entry);

        var history = InvestmentHistory.Calculate(
            [.. assets.Select(static asset => new HistoryAsset(asset.Id, asset.Kind, asset.QuoteAssetId))],
            prices,
            [.. transactions.Select(transaction => new HistoryTransaction(transaction.Id, transaction.PortfolioId, transaction.Day, transaction.Kind, transaction.TransferOutTransactionId, [.. entriesByTransaction[transaction.Id]]))],
            selection,
            from,
            lastDay);

        var symbols = assets.ToDictionary(static asset => asset.Id, static asset => asset.Symbol);

        return new InvestmentHistoryItem
        {
            Days = [.. history.Days.Select(DayItem)],
            Period = PeriodItem(history.Period),
            AssetsWithoutPrice = [.. history.AssetsWithoutPrice.Select(assetId => symbols[assetId]).Order(StringComparer.Ordinal)],
            UnpairedTransfers = history.UnpairedTransfers,
        };
    }

    private static InvestmentDayItem DayItem(HistoryDay day)
    {
        return new InvestmentDayItem
        {
            Day = day.Day,
            Value = Koruna(day.Value),
            Deposits = Koruna(day.Deposits),
            Withdrawals = Koruna(day.Withdrawals),
            Invested = Koruna(day.Invested),
            Profit = Koruna(day.Profit),
        };
    }

    private static InvestmentPeriodItem PeriodItem(HistoryPeriod period)
    {
        return new InvestmentPeriodItem
        {
            From = period.From,
            To = period.To,
            Deposits = Koruna(period.Deposits),
            Withdrawals = Koruna(period.Withdrawals),
            Profit = Koruna(period.Profit),
            TimeWeightedReturn = period.TimeWeightedReturn,
            TimeWeightedReturnAnnual = period.TimeWeightedReturnAnnual,
            MoneyWeightedReturn = period.MoneyWeightedReturn,
            MoneyWeightedReturnAnnual = period.MoneyWeightedReturnAnnual,
        };
    }

    private static decimal Koruna(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }
}
