using EvilBrains.EvilStock.Api.Contract.Assets;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.Assets;

internal sealed class AssetDetailService(ApplicationDbContext dbContext, TimeProvider clock) : IAssetDetailService
{
    public async Task<AssetDetailResult> GetAssetDetail(
        string key,
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        DateOnly? from,
        DateOnly? to,
        CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var lastDay = to ?? today;

        if (InvestmentSelection.RangeFailure(from, lastDay, today) is { } failure)
            return failure;

        if ((tagIds is { Count: > 0 } || untagged) && portfolioIds is { Count: > 0 })
            return InvestmentHistoryFailure.MixedSelection;

        var (selection, _) = await InvestmentSelection.Resolve(dbContext, portfolioIds, tagIds, untagged, token);
        var inputs = await HistoryInputs.Load(dbContext, lastDay, token);
        var history = Calculate(inputs, selection, key, from, lastDay);

        if (history.Holding is not { } holding)
            return AssetDetailFailure.NotFound;

        var portfolios = await AssetHoldingItems.ListPortfolios(dbContext, selection, token);

        return new AssetDetailItem
        {
            From = history.Days.Count > 0 ? history.Days[0].Day : lastDay,
            To = lastDay,
            Holding = AssetHoldingItems.Item(holding, portfolios),
            Days =
            [
                .. history.Days.Select(static day => new AssetDayItem
                {
                    Day = day.Day,
                    Price = day.Price,
                    Quantity = day.Quantity,
                    AverageCost = day.AverageCost,
                    Value = AssetHoldingItems.Koruna(day.Value),
                    Profit = AssetHoldingItems.Koruna(day.Profit),
                }),
            ],
            Trades =
            [
                .. history.Trades.Select(trade => new AssetTradeItem
                {
                    Day = trade.Day,
                    PortfolioId = trade.PortfolioId,
                    Portfolio = portfolios[trade.PortfolioId].Name,
                    Kind = trade.Kind == TransactionKind.Buy ? JournalKind.Buy : JournalKind.Sell,
                    Quantity = trade.Quantity,
                    Price = trade.Price,
                    Amount = AssetHoldingItems.Koruna(trade.Amount),
                    Realized = trade.Kind == TransactionKind.Sell ? AssetHoldingItems.Koruna(trade.Realized) : null,
                }),
            ],
            SelectionValue = AssetHoldingItems.Koruna(history.SelectionValue),
        };
    }

    private static AssetHistorySet Calculate(HistoryInputs inputs, HashSet<Guid> selection, string key, DateOnly? from, DateOnly lastDay)
    {
        using var span = Spans.Source.StartActivity("Calculate asset history");

        span?.SetTag("portfolios", selection.Count);

        return AssetHistory.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, selection, key, from, lastDay);
    }
}
