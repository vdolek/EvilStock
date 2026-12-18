using EvilBrains.EvilStock.Api.Contract.Assets;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Assets;

/// <summary>
/// An asset holding as the API answers it, in CZK rounded to hundredths.
/// </summary>
internal static class AssetHoldingItems
{
    public static async Task<Dictionary<Guid, PortfolioName>> ListPortfolios(ApplicationDbContext dbContext, IReadOnlySet<Guid> selection, CancellationToken token)
    {
        return await dbContext.Portfolios
            .Where(portfolio => selection.Contains(portfolio.Id))
            .Select(static portfolio => new PortfolioName(portfolio.Id, portfolio.Name, portfolio.Account!.Platform, portfolio.Account.Name))
            .ToDictionaryAsync(static portfolio => portfolio.Id, token);
    }

    public static AssetHoldingItem Item(AssetHolding holding, Dictionary<Guid, PortfolioName> portfolios, IReadOnlyDictionary<Guid, HistoryAsset> assets)
    {
        var asset = holding.Asset;
        var cash = asset.Kind == AssetKind.Currency;

        return new AssetHoldingItem
        {
            Key = holding.Key,
            Name = AssetNames.Display(asset.Kind, asset.Symbol, asset.Name),
            Symbol = asset.Symbol,
            Kind = asset.Kind,
            Currency = AssetCurrency.Key(asset, assets),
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

    public static decimal Koruna(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    public static decimal? Koruna(decimal? amount)
    {
        return amount is { } value ? Koruna(value) : null;
    }
}
