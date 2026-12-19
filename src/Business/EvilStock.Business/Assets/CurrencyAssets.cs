using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Assets;

internal static class CurrencyAssets
{
    /// <summary>
    /// The currency asset of each symbol, priced by the ČNB; a missing one is created, also while another transaction
    /// creates it.
    /// </summary>
    public static async Task<ResolvedCurrencies> Resolve(ApplicationDbContext dbContext, IReadOnlyCollection<string> currencies, CancellationToken token)
    {
        var existing = await dbContext.Assets
            .Where(asset => asset.Kind == AssetKind.Currency && currencies.Contains(asset.Symbol))
            .Select(static asset => asset.Symbol)
            .ToListAsync(token);

        // One order of inserts keeps two transactions that wait for each other's currency from a deadlock.
        var missing = currencies.Except(existing, StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
        var created = new List<Guid>();

        foreach (var currency in missing)
        {
            var id = Guid.CreateVersion7();

            var inserted = await dbContext.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO "Assets" ("Id", "Kind", "Symbol", "QuoteAssetId", "PriceSource", "PriceSymbol")
                VALUES ({id}, 'Currency', {currency}, {Asset.CzkId}, 'Cnb', {currency})
                ON CONFLICT ("Kind", "Symbol") DO NOTHING
                """,
                token);

            if (inserted == 1)
                created.Add(id);
        }

        var assets = await dbContext.Assets
            .Where(asset => asset.Kind == AssetKind.Currency && currencies.Contains(asset.Symbol))
            .ToDictionaryAsync(static asset => asset.Symbol, StringComparer.Ordinal, token);

        return new ResolvedCurrencies(assets, assets.Values.Where(asset => created.Contains(asset.Id)).ToList());
    }
}
