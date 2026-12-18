using EvilBrains.EvilStock.Api.Contract.Assets;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.Assets;

internal sealed class AssetHoldingService(ApplicationDbContext dbContext, TimeProvider clock) : IAssetHoldingService
{
    public async Task<AssetHoldingsResult> GetAssetHoldings(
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
        var holdings = Calculate(inputs, selection, from, lastDay);
        var portfolios = await AssetHoldingItems.ListPortfolios(dbContext, selection, token);
        var assets = inputs.Assets.ToDictionary(static asset => asset.Id);

        return new AssetHoldingsItem
        {
            From = holdings.From,
            To = holdings.To,
            Assets = holdings.Assets.Select(holding => AssetHoldingItems.Item(holding, portfolios, assets)).ToArray(),
        };
    }

    private static AssetHoldingSet Calculate(HistoryInputs inputs, HashSet<Guid> selection, DateOnly? from, DateOnly lastDay)
    {
        using var span = Spans.Source.StartActivity("Calculate asset holdings");

        span?.SetTag("portfolios", selection.Count);

        return AssetHoldings.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, selection, from, lastDay);
    }
}
