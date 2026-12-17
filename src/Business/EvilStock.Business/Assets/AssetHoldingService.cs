using EvilBrains.EvilStock.Api.Contract.Assets;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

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
        var portfolios = await dbContext.Portfolios
            .Where(portfolio => selection.Contains(portfolio.Id))
            .Select(static portfolio => new PortfolioName(portfolio.Id, portfolio.Name, portfolio.Account!.Platform, portfolio.Account.Name))
            .ToDictionaryAsync(static portfolio => portfolio.Id, token);

        return new AssetHoldingsItem
        {
            From = holdings.From,
            To = holdings.To,
            Assets = [.. holdings.Assets.Select(holding => Item(holding, portfolios))],
        };
    }

    private static AssetHoldingSet Calculate(HistoryInputs inputs, HashSet<Guid> selection, DateOnly? from, DateOnly lastDay)
    {
        using var span = Spans.Source.StartActivity("Calculate asset holdings");

        span?.SetTag("portfolios", selection.Count);

        return AssetHoldings.Calculate(inputs.Assets, inputs.Prices, inputs.Transactions, selection, from, lastDay);
    }

    private static AssetHoldingItem Item(AssetHolding holding, Dictionary<Guid, PortfolioName> portfolios)
    {
        var asset = holding.Asset;
        var cash = asset.Kind == AssetKind.Currency;

        return new AssetHoldingItem
        {
            Key = holding.Key,
            Name = AssetNames.Display(asset.Kind, asset.Symbol, asset.Name),
            Symbol = asset.Symbol,
            Kind = asset.Kind,
            Isin = asset.Isin,
            Quantity = holding.Quantity,
            Price = holding.Price,
            Value = Koruna(holding.Value),
            Cost = cash ? null : Koruna(holding.Cost),
            AverageCost = holding.AverageCost,
            Unrealized = Koruna(holding.Unrealized),
            Realized = Koruna(holding.Realized),
            Income = Koruna(holding.Income),
            Profit = Koruna(holding.Profit),
            TotalProfit = Koruna(holding.TotalProfit),
            Portfolios =
            [
                .. holding.Portfolios
                    .Select(part => (Part: part, Portfolio: portfolios[part.PortfolioId]))
                    .OrderBy(static pair => pair.Portfolio.Platform)
                    .ThenBy(static pair => pair.Portfolio.Account, StringComparer.Ordinal)
                    .ThenBy(static pair => pair.Portfolio.Name, StringComparer.Ordinal)
                    .Select(pair => new AssetPortfolioItem
                    {
                        PortfolioId = pair.Part.PortfolioId,
                        Name = pair.Portfolio.Name,
                        Platform = pair.Portfolio.Platform,
                        Account = pair.Portfolio.Account,
                        Quantity = pair.Part.Quantity,
                        Value = Koruna(pair.Part.Value),
                        Cost = cash ? null : Koruna(pair.Part.Cost),
                        AverageCost = !cash && pair.Part.Quantity > 0 ? pair.Part.Cost / pair.Part.Quantity : null,
                        Unrealized = Koruna(pair.Part.Unrealized),
                        Realized = Koruna(pair.Part.Realized),
                        Income = Koruna(pair.Part.Income),
                        Profit = Koruna(pair.Part.Profit),
                    }),
            ],
        };
    }

    private static decimal Koruna(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    private static decimal? Koruna(decimal? amount)
    {
        return amount is { } value ? Koruna(value) : null;
    }

    private sealed record PortfolioName(Guid Id, string Name, Platform Platform, string Account);
}
