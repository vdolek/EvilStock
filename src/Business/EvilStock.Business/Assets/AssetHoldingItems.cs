using EvilBrains.EvilStock.Api.Contract.Assets;
using EvilBrains.EvilStock.Business.Investments;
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
            Name = AssetNames.Display(asset.Kind, asset.ShownSymbol, asset.Name),
            Symbol = asset.ShownSymbol,
            Kind = asset.Kind,
            Currency = AssetCurrency.Key(asset, assets),
            Isin = asset.Isin,
            Quantity = holding.Quantity,
            Price = holding.Price,
            Value = Koruna.Round(holding.Value),
            Cost = cash ? null : Koruna.Round(holding.Cost),
            AverageCost = holding.AverageCost,
            Unrealized = Koruna.Round(holding.Unrealized),
            Realized = Koruna.Round(holding.Realized),
            Income = Koruna.Round(holding.Income),
            Profit = Koruna.Round(holding.Profit),
            TotalProfit = Koruna.Round(holding.TotalProfit),
            Portfolios = holding.Portfolios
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
                    Value = Koruna.Round(pair.Part.Value),
                    Cost = cash ? null : Koruna.Round(pair.Part.Cost),
                    AverageCost = !cash && pair.Part.Quantity > 0 ? pair.Part.Cost / pair.Part.Quantity : null,
                    Unrealized = Koruna.Round(pair.Part.Unrealized),
                    Realized = Koruna.Round(pair.Part.Realized),
                    Income = Koruna.Round(pair.Part.Income),
                    Profit = Koruna.Round(pair.Part.Profit),
                })
                .ToArray(),
        };
    }
}
