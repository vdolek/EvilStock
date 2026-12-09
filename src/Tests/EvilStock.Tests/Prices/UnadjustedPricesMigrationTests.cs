using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EvilBrains.EvilStock.Tests.Prices;

public class UnadjustedPricesMigrationTests
{
    [Test]
    public async Task TheMigrationDropsOnlyTheYahooCloses()
    {
        var connectionString = await TestDatabase.CreateDatabase("unadjusted_prices");
        var day = new DateOnly(2026, 3, 10);
        var fund = new Asset { Kind = AssetKind.Fund, Symbol = "FUND GY", QuoteAssetId = Asset.EurId, PriceSource = PriceSource.Yahoo, PriceSymbol = "FUND.DE" };

        await using (var context = TestDatabase.CreateContext(connectionString))
        {
            await context.GetService<IMigrator>().MigrateAsync("20261209195455_ImportRunDelete");

            context.Assets.Add(fund);
            context.Prices.AddRange(new Price { Asset = fund, Day = day, Close = 50 }, new Price { AssetId = Asset.EurId, Day = day, Close = 25 });
            await context.SaveChangesAsync();

            await context.Database.MigrateAsync();
        }

        await using var check = TestDatabase.CreateContext(connectionString);

        Assert.That(await check.Prices.Select(static price => price.AssetId).ToListAsync(), Is.EqualTo([Asset.EurId]));
    }
}
