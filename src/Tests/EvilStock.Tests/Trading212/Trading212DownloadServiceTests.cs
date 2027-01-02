using System.Net;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices.Cnb;
using EvilBrains.EvilStock.Domain.SourceKeys;
using EvilBrains.EvilStock.Domain.Trading212;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.ImportRuns;
using EvilBrains.EvilStock.Tests.Prices;
using EvilBrains.EvilStock.Tests.Prices.Cnb;
using EvilBrains.EvilStock.Tests.SourceKeys;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.Trading212;

public class Trading212DownloadServiceTests
{
    private const long PieId = 7;

    private static readonly string[] ExpectedHoldings = ["Growth:AAA_US_EQ:2", "Hotovost:CZK:4000"];

    private static readonly int[] ExpectedNewRows = [3, 0];

    private static readonly string?[] ExpectedComparisonWarnings = [null, "Growth, AAA_US_EQ: v evidenci 2, v Trading 212 4"];

    private static readonly Trading212Instrument Stock = new("AAA_US_EQ", "US0000000001", "USD");

    private string connectionString = null!;

    private FakeTrading212Client client = null!;

    private FakeCnbClient cnb = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("trading212_download");
    }

    [SetUp]
    public async Task ClearAccount()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Transactions.ExecuteDeleteAsync();
        await context.ImportRuns.ExecuteDeleteAsync();
        await context.Portfolios.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
        await context.Assets.Where(static asset => asset.Kind == AssetKind.Stock).ExecuteDeleteAsync();

        this.cnb = new FakeCnbClient();
        this.client = new FakeTrading212Client { Summary = new Trading212Summary("CZK", new Trading212Cash(4000, 0, 0)) };
        this.client.Pies.Add(new Trading212PieDetail([new Trading212PieInstrument(Stock.Ticker, 2)], new Trading212PieSettings(PieId, "Growth")));
        this.client.Positions.Add(new Trading212Position(Stock, 2, 2));
        this.client.Instruments.Add(new Trading212TradableInstrument(Stock.Ticker, "STOCK", Stock.Isin, Stock.Currency));
        this.client.Histories["orders"].Add(new Trading212OrderItem(
            new Trading212Order(1, "BUY", Stock),
            new Trading212Fill(11, new DateTimeOffset(2026, 3, 10, 10, 0, 0, TimeSpan.Zero), 2, "TRADE", new Trading212WalletImpact("CZK", 1000))));
        this.client.Histories["transactions"].Add(new Trading212CashTransaction("d1", "DEPOSIT", 5000, "CZK", new DateTimeOffset(2026, 3, 1, 9, 0, 0, TimeSpan.Zero)));
    }

    [Test]
    public async Task FirstDownloadBooksTheBuyInItsPie()
    {
        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns.SingleAsync();

        var holdings = await context.Entries
            .GroupBy(static entry => new { Portfolio = entry.Transaction!.Portfolio!.Name, entry.Asset!.Symbol })
            .Select(static group => new { group.Key.Portfolio, group.Key.Symbol, Quantity = group.Sum(static entry => entry.Quantity) })
            .Where(static holding => holding.Quantity != 0)
            .OrderBy(static holding => holding.Portfolio)
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(run.Outcome, Is.EqualTo(ImportOutcome.Succeeded), run.Warnings);
            Assert.That(run.NewRows, Is.EqualTo(2));
            Assert.That(holdings.ConvertAll(static holding => string.Create(CultureInfo.InvariantCulture, $"{holding.Portfolio}:{holding.Symbol}:{holding.Quantity:0.##}")), Is.EqualTo(ExpectedHoldings));
            Assert.That(await context.Portfolios.Where(static portfolio => portfolio.Name == "Growth").Select(static portfolio => portfolio.ExternalId).SingleAsync(), Is.EqualTo("7"));
        }
    }

    [Test]
    public async Task AStockOutsidePiesGetsItsOwnPortfolioNamedByItsNameAndTicker()
    {
        var outside = new Trading212Instrument("BBB_US_EQ", "US0000000002", "USD");

        this.client.Instruments.Add(new Trading212TradableInstrument(outside.Ticker, "STOCK", outside.Isin, outside.Currency, "Beta Corp", "BBB"));
        this.client.Positions.Add(new Trading212Position(outside, 3, 0));
        this.client.Histories["orders"].Add(new Trading212OrderItem(
            new Trading212Order(2, "BUY", outside),
            new Trading212Fill(12, new DateTimeOffset(2026, 3, 11, 10, 0, 0, TimeSpan.Zero), 3, "TRADE", new Trading212WalletImpact("CZK", 600))));
        this.client.Summary = new Trading212Summary("CZK", new Trading212Cash(3400, 0, 0));

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns.SingleAsync();

        var holdings = await context.Entries
            .Where(static entry => entry.Transaction!.Portfolio!.ExternalId == "stock:BBB_US_EQ")
            .GroupBy(static entry => new { Portfolio = entry.Transaction!.Portfolio!.Name, entry.Asset!.Symbol })
            .Select(static group => new { group.Key.Portfolio, group.Key.Symbol, Quantity = group.Sum(static entry => entry.Quantity) })
            .OrderBy(static holding => holding.Symbol)
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(run.Outcome, Is.EqualTo(ImportOutcome.Succeeded), run.Warnings);
            Assert.That(
                holdings.ConvertAll(static holding => string.Create(CultureInfo.InvariantCulture, $"{holding.Portfolio}:{holding.Symbol}:{holding.Quantity:0.##}")),
                Is.EqualTo(["Beta Corp (BBB):BBB_US_EQ:3", "Beta Corp (BBB):CZK:0"]),
                "the stock's portfolio holds the stock and no cash");
        }
    }

    [Test]
    public async Task AnAssetStoredWithoutAShownSymbolTakesTheTickerOfItsExchange()
    {
        await this.Download();

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            Assert.That(
                await context.Assets.Where(static asset => asset.Symbol == "AAA_US_EQ").Select(static asset => asset.ShownSymbol).SingleAsync(),
                Is.EqualTo("AAA_US_EQ"),
                "an instrument without an exchange symbol shows its own code");

            await context.Assets.Where(static asset => asset.Symbol == "AAA_US_EQ").ExecuteUpdateAsync(static setters => setters.SetProperty(static asset => asset.ShownSymbol, (string?)null));
        }

        this.client.Instruments.Clear();
        this.client.Instruments.Add(new Trading212TradableInstrument(Stock.Ticker, "STOCK", Stock.Isin, Stock.Currency, "Alpha Corp", " AAA "));

        await this.Download();

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var asset = await context.Assets.SingleAsync(static asset => asset.Isin == "US0000000001");

            using (Assert.EnterMultipleScope())
            {
                Assert.That(asset.Symbol, Is.EqualTo("AAA_US_EQ"), "the source's code stays the key");
                Assert.That(asset.ShownSymbol, Is.EqualTo("AAA"));
            }
        }
    }

    [Test]
    public async Task ADividendStoresItsGrossAmountInTheCurrencyOfTheInstrument()
    {
        this.client.Histories["dividends"].Add(new Trading212Dividend("v1", 20, "CZK", new DateTimeOffset(2026, 3, 12, 15, 0, 0, TimeSpan.Zero), "DIVIDEND", Stock, 0.5m, 2));
        this.client.Summary = new Trading212Summary("CZK", new Trading212Cash(4020, 0, 0));

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var dividend = await context.Transactions
            .Where(static transaction => transaction.Kind == TransactionKind.Dividend)
            .Select(static transaction => new { transaction.GrossAmount, Currency = transaction.GrossAsset!.Symbol })
            .SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dividend.GrossAmount, Is.EqualTo(1m));
            Assert.That(dividend.Currency, Is.EqualTo("USD"));
        }
    }

    [Test]
    public async Task ADepositAboveTheTaxWithheldFromStoredDividendsIsADeposit()
    {
        this.cnb.Rates.Add(new CnbRate("USD", new DateOnly(2026, 3, 12), 20));
        this.client.Histories["dividends"].Add(new Trading212Dividend("v1", 16, "CZK", new DateTimeOffset(2026, 3, 12, 15, 0, 0, TimeSpan.Zero), "DIVIDEND", Stock, 0.5m, 2));

        await this.Download();

        this.client.Histories["transactions"].Insert(0, new Trading212CashTransaction("d3", "DEPOSIT", 100.5m, "CZK", new DateTimeOffset(2026, 3, 14, 9, 0, 0, TimeSpan.Zero)));
        this.client.Histories["transactions"].Insert(0, new Trading212CashTransaction("d2", "DEPOSIT", 3.5m, "CZK", new DateTimeOffset(2026, 3, 13, 9, 0, 0, TimeSpan.Zero)));

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var booked = await context.Transactions
            .Where(static transaction => transaction.Day > new DateOnly(2026, 3, 12))
            .OrderBy(static transaction => transaction.Day)
            .Select(static transaction => transaction.Kind)
            .ToListAsync();

        Assert.That(booked, Is.EqualTo([TransactionKind.Dividend, TransactionKind.Deposit]), "4 CZK were withheld from the stored dividend");
    }

    [Test]
    public async Task ATitleMissingFromTheInstrumentListIsStoredAsAStock()
    {
        this.client.Instruments.Clear();

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var asset = await context.Assets.SingleAsync(static asset => asset.Isin == "US0000000001");

        using (Assert.EnterMultipleScope())
        {
            Assert.That((asset.Kind, asset.ShownSymbol), Is.EqualTo((AssetKind.Stock, "AAA_US_EQ")));
            Assert.That(await context.Transactions.AnyAsync(static transaction => transaction.Kind == TransactionKind.Buy), Is.True);
        }
    }

    [Test]
    public async Task ABuySkippedBeforeIsBookedWithTheLaterSale()
    {
        this.client.Instruments.Clear();
        this.client.Instruments.Add(new Trading212TradableInstrument(Stock.Ticker, "WARRANT", Stock.Isin, Stock.Currency));
        await this.Download();

        this.client.Instruments.Clear();
        this.client.Pies.Clear();
        this.client.Positions.Clear();
        this.client.Summary = new Trading212Summary("CZK", new Trading212Cash(5200, 0, 0));
        var sale = new Trading212OrderItem(
            new Trading212Order(2, "SELL", Stock),
            new Trading212Fill(12, new DateTimeOffset(2026, 3, 11, 10, 0, 0, TimeSpan.Zero), 2, "TRADE", new Trading212WalletImpact("CZK", 1200)));
        this.client.Histories["orders"].Insert(0, sale);

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns.OrderByDescending(static run => run.Started).ThenByDescending(static run => run.NewRows).FirstAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(run.Outcome, Is.EqualTo(ImportOutcome.Succeeded), run.Warnings);
            Assert.That(await context.Transactions.CountAsync(static transaction => transaction.Kind == TransactionKind.Buy), Is.EqualTo(1));
            Assert.That(await context.Entries.Where(static entry => entry.Asset!.Symbol == "AAA_US_EQ").SumAsync(static entry => entry.Quantity), Is.Zero, "the sale is not booked alone");
        }
    }

    [Test]
    public async Task SecondDownloadStopsAtTheStoredPageAndAddsNothing()
    {
        this.client.PageSize = 1;
        this.client.Histories["transactions"].Add(new Trading212CashTransaction("d0", "DEPOSIT", 100, "CZK", new DateTimeOffset(2026, 2, 1, 9, 0, 0, TimeSpan.Zero)));
        this.client.Summary = new Trading212Summary("CZK", new Trading212Cash(4100, 0, 0));

        await this.Download();
        this.client.PageRequests.Clear();
        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var runs = await context.ImportRuns
            .OrderBy(static run => run.Started)
            .ThenBy(static run => run.NewRows)
            .Select(static run => run.NewRows)
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(runs, Is.EquivalentTo(ExpectedNewRows));
            Assert.That(await context.Transactions.CountAsync(), Is.EqualTo(5));
            Assert.That(this.client.PageRequests, Does.Not.Contain("transactions:1"), "a page of stored items ends the reading");
        }
    }

    [Test]
    public async Task APageOfOrdersNeverFilledDoesNotEndTheReading()
    {
        this.client.PageSize = 1;
        this.client.Histories["orders"].Insert(0, new Trading212OrderItem(new Trading212Order(2, "BUY", Stock)));

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var buys = await context.Transactions.CountAsync(static transaction => transaction.Kind == TransactionKind.Buy);

        Assert.That(buys, Is.EqualTo(1), "the fill behind the order never filled is read");
    }

    [Test]
    public async Task RenamedPieRenamesItsPortfolio()
    {
        await this.Download();

        this.client.Pies[0] = this.client.Pies[0] with { Settings = new Trading212PieSettings(PieId, "Income") };
        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);

        Assert.That(await context.Portfolios.Where(static portfolio => portfolio.ExternalId == "7").Select(static portfolio => portfolio.Name).SingleAsync(), Is.EqualTo("Income"));
    }

    [Test]
    public async Task FailedReadRecordsTheRunAndNoTransaction()
    {
        this.client.PositionsFailure = new HttpRequestException("down", inner: null, HttpStatusCode.ServiceUnavailable);

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns.SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(run.Outcome, Is.EqualTo(ImportOutcome.Failed));
            Assert.That(run.Error, Is.EqualTo(nameof(HttpRequestException)));
            Assert.That(run.HttpStatus, Is.EqualTo(503));
            Assert.That(await context.Transactions.AnyAsync(), Is.False);
        }
    }

    [Test]
    public async Task TwoTickersOfOneIsinKeepTheirOwnAssets()
    {
        var milan = new Trading212Instrument("AAAm_EQ", Stock.Isin, Stock.Currency);

        this.client.Pies[0] = new Trading212PieDetail([new Trading212PieInstrument(Stock.Ticker, 2), new Trading212PieInstrument(milan.Ticker, 1)], new Trading212PieSettings(PieId, "Growth"));
        this.client.Positions.Add(new Trading212Position(milan, 1, 1));
        this.client.Instruments.Add(new Trading212TradableInstrument(milan.Ticker, "ETF", milan.Isin, milan.Currency));
        this.client.Summary = new Trading212Summary("CZK", new Trading212Cash(3500, 0, 0));
        var milanBuy = new Trading212OrderItem(
            new Trading212Order(2, "BUY", milan),
            new Trading212Fill(12, new DateTimeOffset(2026, 3, 10, 10, 1, 0, TimeSpan.Zero), 1, "TRADE", new Trading212WalletImpact("CZK", 500)));

        this.client.Histories["orders"].Insert(0, milanBuy);

        await this.Download();
        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var outcomes = await context.ImportRuns.Select(static run => run.Outcome).ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcomes, Is.All.EqualTo(ImportOutcome.Succeeded), "a run after the first finds an asset for each ticker");
            Assert.That(await context.Assets.CountAsync(static asset => asset.Isin == Stock.Isin), Is.EqualTo(2));
        }
    }

    [Test]
    public async Task AYoungFillWaitsWithoutADifference()
    {
        var youngBuy = new Trading212OrderItem(
            new Trading212Order(3, "BUY", Stock),
            new Trading212Fill(13, new DateTimeOffset(2026, 3, 11, 11, 55, 0, TimeSpan.Zero), 1, "TRADE", new Trading212WalletImpact("CZK", 500)));

        this.client.Histories["orders"].Insert(0, youngBuy);

        this.client.Positions[0] = new Trading212Position(Stock, 3, 3);
        this.client.Pies[0] = new Trading212PieDetail([new Trading212PieInstrument(Stock.Ticker, 3)], new Trading212PieSettings(PieId, "Growth"));
        this.client.Summary = new Trading212Summary("CZK", new Trading212Cash(3500, 0, 0));

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns.SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(run.Outcome, Is.EqualTo(ImportOutcome.Succeeded), run.Warnings);
            Assert.That(run.NewRows, Is.EqualTo(2), "the fill of the last 15 minutes waits for the next run");
        }
    }

    [Test]
    public async Task TheComparisonWaitsForThePricesOfTheStocks()
    {
        this.client.Pies[0] = new Trading212PieDetail([new Trading212PieInstrument(Stock.Ticker, 4)], new Trading212PieSettings(PieId, "Growth"));

        await this.Download();

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var pricesDownloaded = DateTime.UtcNow.AddMinutes(1);

            context.ImportRuns.AddRange(
                new ImportRun { Source = DataSource.Cnb, Started = pricesDownloaded, Finished = pricesDownloaded, Outcome = ImportOutcome.Succeeded },
                new ImportRun { Source = DataSource.Yahoo, Started = pricesDownloaded, Finished = pricesDownloaded, Outcome = ImportOutcome.Failed });
            await context.SaveChangesAsync();
        }

        await this.Download();

        await using var check = TestDatabase.CreateContext(this.connectionString);
        var warnings = await check.ImportRuns
            .Where(static run => run.Source == DataSource.Trading212)
            .OrderBy(static run => run.Sequence)
            .Select(static run => run.Warnings)
            .ToListAsync();

        Assert.That(warnings, Is.EqualTo(ExpectedComparisonWarnings), "the pieces are compared once a price download reached the stock");
    }

    [Test]
    public async Task APieNamedAsTheCashPortfolioGetsItsId()
    {
        this.client.Pies[0] = this.client.Pies[0] with { Settings = new Trading212PieSettings(PieId, "Hotovost") };

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);

        Assert.That(await context.Portfolios.Where(static portfolio => portfolio.ExternalId == "7").Select(static portfolio => portfolio.Name).SingleAsync(), Is.EqualTo("Hotovost (7)"));
    }

    [TestCase(HttpStatusCode.ServiceUnavailable, ImportOutcome.Failed)]
    [TestCase(HttpStatusCode.TooManyRequests, ImportOutcome.Failed)]
    [TestCase(HttpStatusCode.Forbidden, ImportOutcome.SucceededWithWarnings)]
    public async Task OnlyAMissingPermissionLeavesThePiesOut(HttpStatusCode status, ImportOutcome outcome)
    {
        this.client.PiesFailure = new HttpRequestException("pies", inner: null, status);

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);

        Assert.That(await context.ImportRuns.Select(static run => run.Outcome).SingleAsync(), Is.EqualTo(outcome), "a passing failure must not book the trades outside Pies for good");
    }

    [Test]
    public async Task AHistoryPagingOnWithoutEndFailsTheRun()
    {
        this.client.PageSize = 1;
        this.client.Endless = true;
        this.client.Histories["transactions"].Add(new Trading212CashTransaction("d0", "DEPOSIT", 100, "CZK", new DateTimeOffset(2026, 2, 1, 9, 0, 0, TimeSpan.Zero)));

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns.SingleAsync();

        Assert.That(run.Error, Is.EqualTo(nameof(FormatException)));
    }

    [Test]
    public async Task AHistoryOfTooManyItemsFailsTheRun()
    {
        var transaction = new Trading212CashTransaction("x1", "DEPOSIT", 1, "CZK", new DateTimeOffset(2026, 3, 5, 9, 0, 0, TimeSpan.Zero));

        this.client.PageSize = 25_001;
        this.client.Histories["transactions"].AddRange(Enumerable.Repeat(transaction, 50_002));

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns.SingleAsync();

        Assert.That(run.Error, Is.EqualTo(nameof(FormatException)), "the items of a history are bounded across its pages");
    }

    [Test]
    public async Task EveryDownloadRepeatsTheWarningOfAnItemNotStored()
    {
        this.client.PageSize = 1;
        this.client.Histories["transactions"].Insert(0, new Trading212CashTransaction("x1", "CASHBACK", 1, "CZK", new DateTimeOffset(2026, 3, 5, 9, 0, 0, TimeSpan.Zero)));

        await this.Download();
        this.client.PageRequests.Clear();
        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var warnings = await context.ImportRuns
            .Select(static run => run.Warnings)
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(warnings, Is.All.EqualTo("Pohyb CASHBACK 2026-03-05 se neukládá"));
            Assert.That(warnings, Has.Count.EqualTo(2));
            Assert.That(this.client.PageRequests, Does.Not.Contain("transactions:1"), "a remembered item counts as stored");
        }
    }

    [Test]
    public async Task ADeletedDownloadComesBackWithTheNextOne()
    {
        this.client.PageSize = 1;

        await this.Download();

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var download = await context.ImportRuns.SingleAsync();
            await ImportRunServices.Create(context).DeleteImportRun(download.Id, CancellationToken.None);
        }

        await this.Download();

        await using var after = TestDatabase.CreateContext(this.connectionString);
        var latest = await after.ImportRuns.SingleAsync(static run => run.Deleted == null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await after.ImportRuns.CountAsync(static run => run.Deleted != null), Is.EqualTo(1), "the first download is deleted");
            Assert.That(await after.Transactions.CountAsync(), Is.EqualTo(4), "the delete takes back the cash moves of a Pie with their trade");
            Assert.That(latest.NewRows, Is.EqualTo(2), "the next download reads past the deleted items");
            Assert.That(await after.Portfolios.Select(static portfolio => portfolio.Name).Order().ToListAsync(), Is.EqualTo(["Growth", "Hotovost"]));
        }
    }

    [Test]
    public async Task TheInstrumentsAreReadOutsideTheDatabaseTransaction()
    {
        var inTransaction = new List<bool>();

        await this.Download(context => this.client.Listing = () => inTransaction.Add(context.Database.CurrentTransaction is not null));

        Assert.That(inTransaction, Is.EqualTo([false]), "the instruments are read once, before the transaction of the save opens");
    }

    [Test]
    public async Task AnEnteredSpinOffSharesItsPiecesStopsWarningAndCanBeTakenBack()
    {
        var spunOff = new Trading212Instrument("NEW_US_EQ", "US0000000009", "USD");

        this.client.Histories["orders"].Add(new Trading212OrderItem(
            new Trading212Order(9, "BUY", spunOff),
            new Trading212Fill(99, new DateTimeOffset(2026, 3, 11, 9, 0, 0, TimeSpan.Zero), 0.5m, "SPIN_OFF", new Trading212WalletImpact("CZK", 0))));

        await this.Download();
        var waiting = await this.Events(static async service => await service.ListTrading212Events(CancellationToken.None));
        var entry = waiting.Events.Single().Entry with { FromAssetId = waiting.Events.Single().HeldTitles.Single().AssetId, CostPercent = 25 };
        var failure = await this.Events(async service => await service.SaveTrading212Event(eventId: null, entry, CancellationToken.None));
        await this.Download();

        var entered = (await this.Events(static async service => await service.ListTrading212Events(CancellationToken.None))).Events.Single();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var booked = await context.Entries
            .Where(static stored => stored.Transaction!.CorporateEventId != null)
            .Select(static stored => new { Portfolio = stored.Transaction!.Portfolio!.Name, stored.Asset!.Symbol, stored.Quantity })
            .SingleAsync();
        var warnings = await context.ImportRuns.OrderBy(static run => run.Started).ThenBy(static run => run.Id).Select(static run => run.Warnings).ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failure, Is.Null);
            Assert.That((booked.Portfolio, booked.Symbol, booked.Quantity), Is.EqualTo(("Growth", "NEW_US_EQ", 0.5m)));
            Assert.That(warnings[0], Does.Contain("SPIN_OFF"));
            Assert.That(warnings[^1] ?? "", Does.Not.Contain("SPIN_OFF"), "an entered event warns no more");
            Assert.That((entered.Id, entered.Entry.CostPercent), Is.EqualTo((entered.Id, (decimal?)25)));
            Assert.That(entered.Id, Is.Not.Null);
        }

        await this.Events(async service => await service.DeleteTrading212Event(entered.Id!.Value, CancellationToken.None));
        var again = await this.Events(static async service => await service.ListTrading212Events(CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(again.Events.Single().Id, Is.Null, "a deleted event waits again");
            Assert.That(await context.Transactions.AnyAsync(static stored => stored.CorporateEventId != null), Is.False);
        }
    }

    private async Task<TResult> Events<TResult>(Func<ITrading212EventService, Task<TResult>> call)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await call(new Trading212EventService(context, new PostgresDistributedLock(context, TestUserContext.Default()), Options.Create(new Trading212Options())));
    }

    private async Task Download(Action<DbContext>? watch = null)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        watch?.Invoke(context);
        var options = Options.Create(new Trading212Options());
        var clock = new FixedClock(new DateTimeOffset(2026, 3, 11, 12, 0, 0, TimeSpan.Zero));
        var runs = new ImportRunRecorder(context, TestUserContext.Default(), new PriceDownloadSignal(), clock);

        var service = new Trading212DownloadService(
            context,
            TestUserContext.Default(),
            new PostgresDistributedLock(context, TestUserContext.Default()),
            this.client,
            new Trading212Store(context, this.client, options, Options.Create(new DownloadOptions()), this.cnb, runs),
            new Trading212DownloadSignal(),
            runs,
            FakeSourceKeyStore.With(KeySource.Trading212, "key", "secret"),
            options,
            clock,
            NullLogger<Trading212DownloadService>.Instance);

        await service.DownloadTrading212(Trading212DownloadTrigger.Manual, CancellationToken.None);
    }
}
