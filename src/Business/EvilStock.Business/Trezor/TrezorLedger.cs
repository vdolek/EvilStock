using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Domain.Prices;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Trezor;

/// <summary>
/// The portfolios, coins and holdings of a Trezor account, which the uploads and the downloads both book into.
/// </summary>
internal sealed class TrezorLedger(ApplicationDbContext dbContext)
{
    public async Task<HashSet<string>> ListDedupeKeys(Guid accountId, CancellationToken token)
    {
        return await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId && transaction.DedupeKey != null)
            .Select(static transaction => transaction.DedupeKey!)
            .ToHashSetAsync(StringComparer.Ordinal, token);
    }

    /// <summary>
    /// The portfolio of each coin, created with its first transaction.
    /// </summary>
    public async Task<ResolvedNames> ResolvePortfolios(Guid accountId, IEnumerable<string> coins, CancellationToken token)
    {
        var names = coins.Distinct(StringComparer.Ordinal).ToList();

        var portfolios = await dbContext.Portfolios
            .Where(portfolio => portfolio.AccountId == accountId && names.Contains(portfolio.Name))
            .ToDictionaryAsync(static portfolio => portfolio.Name, static portfolio => portfolio.Id, StringComparer.Ordinal, token);

        var created = names
            .Where(name => !portfolios.ContainsKey(name))
            .Order(StringComparer.Ordinal)
            .ToList();

        foreach (var name in created)
            portfolios[name] = dbContext.Portfolios.Add(new Portfolio { AccountId = accountId, Name = name }).Entity.Id;

        return new ResolvedNames(portfolios, created);
    }

    /// <summary>
    /// Every coin booked has a Yahoo symbol and is priced in US dollars.
    /// </summary>
    public async Task<ResolvedNames> ResolveAssets(IEnumerable<string> coins, CancellationToken token)
    {
        var symbols = coins.Distinct(StringComparer.Ordinal).ToList();

        var assets = await dbContext.Assets
            .Where(asset => asset.Kind == AssetKind.Crypto && symbols.Contains(asset.Symbol))
            .ToDictionaryAsync(static asset => asset.Symbol, static asset => asset.Id, StringComparer.Ordinal, token);

        var created = symbols
            .Where(coin => !assets.ContainsKey(coin))
            .Order(StringComparer.Ordinal)
            .ToList();

        foreach (var coin in created)
        {
            assets[coin] = dbContext.Assets
                .Add(new Asset
                {
                    Kind = AssetKind.Crypto,
                    Symbol = coin,
                    QuoteAssetId = Asset.UsdId,
                    PriceSource = PriceSource.Yahoo,
                    PriceSymbol = CryptoPrices.YahooSymbolOrDefault(coin),
                })
                .Entity.Id;
        }

        return new ResolvedNames(assets, created);
    }

    /// <summary>
    /// The change of each holding of the account on each day.
    /// </summary>
    public async Task<List<HoldingChange>> ListHoldingChanges(Guid accountId, CancellationToken token)
    {
        // Summed here, as a database sum of 18 places may not fit a decimal.
        var entries = await dbContext.Entries
            .Where(entry => entry.Transaction!.Portfolio!.AccountId == accountId)
            .Select(static entry => new HoldingChange(entry.Transaction!.Portfolio!.Name, entry.AssetId, entry.Asset!.Symbol, entry.Transaction.Day, entry.Quantity))
            .ToListAsync(token);

        return
        [
            .. entries
                .GroupBy(static change => (change.Portfolio, change.AssetId, change.Symbol, change.Day))
                .Select(static day => new HoldingChange(day.Key.Portfolio, day.Key.AssetId, day.Key.Symbol, day.Key.Day, day.Sum(static change => change.Quantity))),
        ];
    }
}
