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

        if (RangeFailure(from, lastDay, today) is { } failure)
            return failure;

        var selection = portfolioIds is { Count: > 0 }
            ? [.. portfolioIds]
            : await dbContext.Portfolios
                .Select(static portfolio => portfolio.Id)
                .ToHashSetAsync(token);

        var assets = await dbContext.Assets
            .Select(static asset => new HistoryAsset(asset.Id, asset.Kind, asset.QuoteAssetId))
            .ToListAsync(token);

        var prices = await dbContext.Prices
            .Where(price => price.Day <= lastDay)
            .Select(static price => new HistoryPrice(price.AssetId, price.Day, price.Close))
            .ToListAsync(token);

        // A transfer pair may end after the last day; the ledger pairs before it cuts.
        var transactions = await dbContext.Transactions
            .Select(static transaction => new HistoryTransaction(
                transaction.Id,
                transaction.PortfolioId,
                transaction.Day,
                transaction.Kind,
                transaction.TransferOutTransactionId,
                transaction.Entries
                    .Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity))
                    .ToList()))
            .ToListAsync(token);

        var history = InvestmentHistory.Calculate(assets, prices, transactions, selection, from, lastDay);

        var withoutPrice = await dbContext.Assets
            .Where(asset => history.AssetsWithoutPrice.Contains(asset.Id))
            .Select(static asset => asset.Symbol)
            .ToListAsync(token);

        return new InvestmentHistoryItem
        {
            Days = [.. history.Days.Select(DayItem)],
            Period = PeriodItem(history.Period),
            AssetsWithoutPrice = [.. withoutPrice.Order(StringComparer.Ordinal)],
            UnpairedTransfers = history.UnpairedTransfers,
        };
    }

    private static InvestmentHistoryFailure? RangeFailure(DateOnly? from, DateOnly lastDay, DateOnly today)
    {
        if (from < FirstDay)
            return InvestmentHistoryFailure.FromOutOfRange;

        if (lastDay < FirstDay || lastDay > today)
            return InvestmentHistoryFailure.ToOutOfRange;

        return from > lastDay ? InvestmentHistoryFailure.FromAfterTo : null;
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
