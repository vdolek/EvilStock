using System.Net;
using EvilBrains.EvilStock.Api.Contract.Stocks;
using EvilBrains.EvilStock.Business.Stocks;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Stocks;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Prices;
using EvilBrains.EvilStock.Tests.Prices.Yahoo;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Tests.Stocks;

public class StockServiceTests
{
    private static readonly DateOnly Friday = new(2026, 5, 29);

    private readonly FixedClock clock = new(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));

    private FakeYahooClient yahoo = null!;

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("stock_service");
    }

    [SetUp]
    public async Task ClearAssets()
    {
        this.yahoo = new FakeYahooClient();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Entries.ExecuteDeleteAsync();
        await context.Transactions.ExecuteDeleteAsync();
        await context.Portfolios.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
        await context.Assets
            .Where(static asset => asset.Kind != AssetKind.Currency)
            .ExecuteDeleteAsync();
    }

    [Test]
    public async Task AStockIsVerifiedWithItsLastCloseAndThePortfoliosHoldingIt()
    {
        this.yahoo.Charts["MSFT"] = Chart("USD", "EQUITY", new DayClose(Friday.AddDays(-1), 410), new DayClose(Friday, 412.3m));
        await this.Hold("MSFT_US_EQ", "MSFT");

        var stock = await this.Run(static async service => await service.GetStock("msft", CancellationToken.None));

        var item = (StockItem)stock.Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item with { HeldIn = [] }, Is.EqualTo(new StockItem { Symbol = "MSFT", Name = "Name", Exchange = "Exchange", Currency = "USD", Price = 412.3m, PriceDay = Friday, HeldIn = [] }));
            Assert.That(item.HeldIn, Is.EqualTo([new StockHolderItem { Platform = Platform.Trading212, Account = "Invest", Portfolio = "Main" }]));
        }
    }

    [Test]
    public async Task AStockIsRefusedWhenYahooHasNoCloseOrItIsNoStockInAKeptCurrency()
    {
        this.yahoo.Charts["EMPTY"] = Chart("USD", "EQUITY");
        this.yahoo.Charts["SHEL.L"] = Chart("GBP", "EQUITY", new DayClose(Friday, 27.4m));
        this.yahoo.Charts["VWCE.DE"] = Chart("EUR", "ETF", new DayClose(Friday, 140));
        this.yahoo.Failures["DOWN"] = new HttpRequestException("Bad Gateway", inner: null, HttpStatusCode.BadGateway);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Run(static async service => await service.GetStock("NOPE", CancellationToken.None))).Value, Is.EqualTo(StockFailure.NotFound));
            Assert.That((await this.Run(static async service => await service.GetStock("EMPTY", CancellationToken.None))).Value, Is.EqualTo(StockFailure.NotFound), "a stock without a recent close has no price to value it by");
            Assert.That((await this.Run(static async service => await service.GetStock("BAD SYMBOL", CancellationToken.None))).Value, Is.EqualTo(StockFailure.NotFound));
            Assert.That((await this.Run(static async service => await service.GetStock("DOWN", CancellationToken.None))).Value, Is.EqualTo(StockFailure.SourceUnavailable));
            Assert.That((await this.Run(static async service => await service.GetStock("SHEL.L", CancellationToken.None))).Value, Is.EqualTo(new StockRejection("SHEL.L se obchoduje v GBP. Zatím jdou jen akcie v korunách, eurech a dolarech.")));
            Assert.That((await this.Run(static async service => await service.GetStock("VWCE.DE", CancellationToken.None))).Value, Is.EqualTo(new StockRejection("VWCE.DE není akcie.")));
        }
    }

    [Test]
    public async Task AShareAssetReusesTheAssetPricedByTheSymbolAndOtherwiseIsNew()
    {
        this.yahoo.Charts["MSFT"] = Chart("USD", "EQUITY", new DayClose(Friday, 412.3m));
        this.yahoo.Charts["SAP.DE"] = Chart("EUR", "EQUITY", new DayClose(Friday, 230));
        var heldId = await this.Hold("MSFT_US_EQ", "MSFT");

        var reused = await this.Resolve("MSFT");
        var created = await this.Resolve("SAP.DE");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(reused.Id, Is.EqualTo(heldId));
            Assert.That(
                (created.Kind, created.Symbol, created.Name, created.Exchange, created.QuoteAssetId, created.PriceSource, created.PriceSymbol),
                Is.EqualTo((AssetKind.Stock, "SAP.DE", "Name", "Exchange", (Guid?)Asset.EurId, PriceSource.Yahoo, "SAP.DE")));
        }
    }

    [Test]
    public async Task AShareAssetIsRefusedWhenItsSymbolNamesAnAssetNotPricedByIt()
    {
        this.yahoo.Charts["AWDFK"] = Chart("CZK", "EQUITY", new DayClose(Friday, 1));
        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            context.Assets.Add(new Asset { Id = Guid.CreateVersion7(), Kind = AssetKind.Stock, Symbol = "AWDFK", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.None });
            await context.SaveChangesAsync();
        }

        var result = await this.Run(static async service => await service.ResolveShareAsset("AWDFK", CancellationToken.None));

        Assert.That(result.Value, Is.EqualTo(new StockRejection("Symbol AWDFK už v evidenci nese jiné aktivum.")));
    }

    [Test]
    public async Task ASearchOffersYahoosStocksOrSaysYahooIsUnavailable()
    {
        this.yahoo.StockOffers["simil"] = [new StockOffer("SMWB", "Similarweb Ltd.", "NYSE")];
        this.yahoo.Failures["down"] = new HttpRequestException("Timeout");

        var offers = await this.Run(static async service => await service.SearchStocks(" simil ", CancellationToken.None));
        var down = await this.Run(static async service => await service.SearchStocks("down", CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That((IReadOnlyList<StockOfferItem>)offers.Value, Is.EqualTo([new StockOfferItem { Symbol = "SMWB", Name = "Similarweb Ltd.", Exchange = "NYSE" }]));
            Assert.That(down.Value, Is.EqualTo(StockFailure.SourceUnavailable));
        }
    }

    private static PriceChart Chart(string currency, string instrumentType, params DayClose[] closes)
    {
        return new PriceChart(currency, closes, Splits: [], Name: "Name", Exchange: "Exchange", InstrumentType: instrumentType);
    }

    private async Task<T> Run<T>(Func<StockService, Task<T>> action)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await action(new StockService(context, this.yahoo, this.clock));
    }

    private async Task<Asset> Resolve(string symbol)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var result = await new StockService(context, this.yahoo, this.clock).ResolveShareAsset(symbol, CancellationToken.None);

        await context.SaveChangesAsync();

        return (Asset)result.Value;
    }

    /// <summary>
    /// A Trading 212 portfolio holding a stock priced by a Yahoo symbol.
    /// </summary>
    private async Task<Guid> Hold(string symbol, string priceSymbol)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var asset = new Asset { Id = Guid.CreateVersion7(), Kind = AssetKind.Stock, Symbol = symbol, QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo, PriceSymbol = priceSymbol };
        var portfolio = new Portfolio { Name = "Main", Account = new Account { Platform = Platform.Trading212, Name = "Invest" } };

        context.Transactions.Add(new Transaction { Portfolio = portfolio, Day = Friday, Kind = TransactionKind.Buy, Entries = [new Entry { Asset = asset, Quantity = 1 }] });
        await context.SaveChangesAsync();

        return asset.Id;
    }
}
