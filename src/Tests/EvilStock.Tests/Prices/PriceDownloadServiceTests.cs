using System.Net;
using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Cnb;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Prices.Binance;
using EvilBrains.EvilStock.Tests.Prices.Cnb;
using EvilBrains.EvilStock.Tests.Prices.Yahoo;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.Prices;

public class PriceDownloadServiceTests
{
    private const string FundSymbol = "EXW1.DE";

    private const string CoinSymbol = "BTCUSDT";

    private static readonly DateOnly FirstEntry = new(2026, 3, 10);

    private static readonly DateOnly Today = new(2026, 3, 11);

    private string connectionString = null!;

    private Guid fundId;

    private Guid coinId;

    private FakeCnbClient cnb = null!;

    private FakeYahooClient yahoo = null!;

    private FakeBinanceClient binance = null!;

    private FixedClock clock = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("price_download");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        var fund = new Asset { Kind = AssetKind.Fund, Symbol = "SX5EEX GY", QuoteAssetId = Asset.EurId, PriceSource = PriceSource.Yahoo, PriceSymbol = FundSymbol };
        var coin = new Asset { Kind = AssetKind.Crypto, Symbol = "BTC", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Binance, PriceSymbol = CoinSymbol };
        var portfolio = new Portfolio { Name = "Main", Account = new Account { Platform = Platform.Portu, Name = "Main" } };

        context.Assets.AddRange(fund, new Asset { Kind = AssetKind.Fund, Symbol = "UNHELD", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo });
        context.Transactions.Add(new Transaction
        {
            Portfolio = portfolio,
            Day = FirstEntry,
            Kind = TransactionKind.Buy,
            Entries = [new Entry { AssetId = Asset.EurId, Quantity = -100 }, new Entry { Asset = fund, Quantity = 2 }],
        });
        context.Transactions.Add(new Transaction
        {
            Portfolio = portfolio,
            Day = FirstEntry,
            Kind = TransactionKind.Reward,
            Entries = [new Entry { Asset = coin, Quantity = 1 }],
        });

        await context.SaveChangesAsync();

        this.fundId = fund.Id;
        this.coinId = coin.Id;
    }

    [SetUp]
    public async Task ClearPrices()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Prices.ExecuteDeleteAsync();
        await context.Splits.ExecuteDeleteAsync();
        await context.ImportRuns.ExecuteDeleteAsync();
        await context.Transactions
            .Where(static transaction => transaction.Entries.Any(static entry => entry.Asset!.Kind == AssetKind.Stock || (entry.Asset.Kind == AssetKind.Crypto && entry.Asset.Symbol != "BTC")))
            .ExecuteDeleteAsync();
        await context.Assets.Where(static asset => asset.Kind == AssetKind.Stock || (asset.Kind == AssetKind.Crypto && asset.Symbol != "BTC")).ExecuteDeleteAsync();

        this.cnb = new FakeCnbClient();
        this.cnb.Rates.AddRange(Enumerable.Range(0, 11).Select(static day => new CnbRate("EUR", new DateOnly(2026, 3, 1).AddDays(day), 25)));
        this.cnb.Rates.Add(new CnbRate("USD", new DateOnly(2026, 3, 10), 21));

        this.clock = new FixedClock(new DateTimeOffset(2026, 3, 11, 12, 0, 0, TimeSpan.Zero));
        this.yahoo = new FakeYahooClient();
        this.yahoo.Charts[FundSymbol] = Chart("EUR", 50);
        this.binance = new FakeBinanceClient();
        this.binance.Closes[CoinSymbol] = [new DayClose(FirstEntry.AddDays(-8), 1), new DayClose(FirstEntry, 90_000), new DayClose(Today, 91_000)];
    }

    [Test]
    public async Task ADownloadStoresEverySourceAndRecordsItsRuns()
    {
        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var runs = await context.ImportRuns
            .OrderBy(static run => run.Source)
            .Select(static run => new { run.Source, run.Outcome, run.NewRows })
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(this.cnb.Years, Is.EqualTo([2026]));
            Assert.That(
                runs.Select(static run => (run.Source, run.Outcome, run.NewRows)),
                Is.EqualTo([(DataSource.Cnb, ImportOutcome.Succeeded, 10), (DataSource.Yahoo, ImportOutcome.Succeeded, 2), (DataSource.Binance, ImportOutcome.Succeeded, 2)]),
                "a close before the overlap is not stored");
            Assert.That(item.Skipped, Is.False);
        }
    }

    [Test]
    public async Task TodaysPriceIsReplacedByTheNextDownload()
    {
        await this.Download();

        this.yahoo.Charts[FundSymbol] = Chart("EUR", 51);

        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var close = await context.Prices
            .Where(price => price.AssetId == this.fundId && price.Day == Today)
            .Select(static price => price.Close)
            .SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(close, Is.EqualTo(51m));
            Assert.That(item.Sources.Single(static source => source.Source == DataSource.Yahoo).NewRows, Is.Zero, "the days were stored before");
        }
    }

    [Test]
    public async Task APriceInAnotherCurrencyIsNotStored()
    {
        this.yahoo.Charts[FundSymbol] = Chart("USD", 50);

        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var stored = await context.Prices.AnyAsync(price => price.AssetId == this.fundId);
        var yahooRun = item.Sources.Single(static source => source.Source == DataSource.Yahoo);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(stored, Is.False);
            Assert.That(yahooRun.Outcome, Is.EqualTo(ImportOutcome.Failed));
            Assert.That(yahooRun.Warnings, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task OnlyAScheduledDownloadWithinAnIntervalOfTheLastIsSkipped()
    {
        await this.Download();

        this.clock.Now -= TimeSpan.FromMinutes(30);

        var manual = await this.Download(PriceDownloadTrigger.Manual);

        this.clock.Now -= TimeSpan.FromMinutes(1);

        var early = await this.Download(PriceDownloadTrigger.Scheduled);

        this.clock.Now -= TimeSpan.FromMinutes(59);

        var due = await this.Download(PriceDownloadTrigger.Scheduled);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(manual.Skipped, Is.False, "a manual download runs whenever asked");
            Assert.That(early.Skipped, Is.True, "59 minutes after the manual download");
            Assert.That(due.Skipped, Is.False, "an hour after the manual download");
        }
    }

    [Test]
    public async Task AnImportAddingTransactionsMakesTheScheduledDownloadDueUntilOneRuns()
    {
        var downloaded = this.clock.Now;

        await this.Download();

        this.clock.Now = downloaded + TimeSpan.FromMinutes(10);
        await this.AddImportRun(newRows: 0);

        var nothingNew = await this.Download();

        this.clock.Now = downloaded + TimeSpan.FromMinutes(20);
        await this.AddImportRun(newRows: 5);

        var pending = (await this.State()).Pending;
        var afterImport = await this.Download();

        this.clock.Now = downloaded + TimeSpan.FromMinutes(30);

        var pendingAfter = (await this.State()).Pending;
        var again = await this.Download();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(nothingNew.Skipped, Is.True, "an import without new transactions changes nothing");
            Assert.That(pending, Is.True, "an import with new transactions leaves the state pending");
            Assert.That(afterImport.Skipped, Is.False, "an import with new transactions makes the download due");
            Assert.That(pendingAfter, Is.False, "the download after the import clears pending");
            Assert.That(again.Skipped, Is.True, "the download after the import satisfied it");
        }
    }

    [Test]
    public async Task AnImportFinishedDuringADownloadStaysPending()
    {
        var start = this.clock.Now.UtcDateTime;

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            context.ImportRuns.AddRange(
                new ImportRun { Source = DataSource.Cnb, Started = start, Finished = start.AddSeconds(5), Outcome = ImportOutcome.Succeeded },
                new ImportRun { Source = DataSource.Portu, Started = start, Finished = start.AddSeconds(10), Outcome = ImportOutcome.Succeeded, NewRows = 5 },
                new ImportRun { Source = DataSource.Yahoo, Started = start.AddSeconds(20), Finished = start.AddSeconds(30), Outcome = ImportOutcome.Succeeded },
                new ImportRun { Source = DataSource.Binance, Started = start.AddSeconds(30), Finished = start.AddSeconds(40), Outcome = ImportOutcome.Succeeded });

            await context.SaveChangesAsync();
        }

        Assert.That((await this.State()).Pending, Is.True, "the download listed its assets before the import ended");
    }

    [Test]
    public async Task ADownloadWhileAnotherRunsIsSkipped()
    {
        await using var other = TestDatabase.CreateContext(this.connectionString);
        await using var held = await new PostgresDistributedLock(other).TryAcquire(LockName.PriceDownload, CancellationToken.None);

        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Skipped, Is.True);
            Assert.That(this.yahoo.Requests, Is.Empty);
            Assert.That(await context.ImportRuns.AnyAsync(), Is.False, "a skipped run leaves no record");
        }
    }

    [Test]
    public async Task AnAssetWithoutASymbolKeepsTheFirstCandidateInItsCurrency()
    {
        await this.AddStockWithoutSymbol();

        this.yahoo.IsinOffers["US0000000001"] = ["ABC.TO"];
        this.yahoo.Charts["ABC.TO"] = Chart("CAD", 13);
        this.yahoo.Charts["ABC"] = Chart("USD", 10);

        await this.Download();

        this.yahoo.Requests.Clear();

        await this.Download(PriceDownloadTrigger.Manual);

        await using var check = TestDatabase.CreateContext(this.connectionString);
        var stored = await check.Assets.SingleAsync(static asset => asset.Symbol == "ABC_US_EQ");
        var close = await check.Prices.SingleAsync(price => price.AssetId == stored.Id && price.Day == Today);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(stored.PriceSymbol, Is.EqualTo("ABC"), "the Toronto offer is in Canadian dollars");
            Assert.That(close.Close, Is.EqualTo(10m));
            Assert.That(this.yahoo.Requests.Select(static request => request.Symbol), Does.Not.Contain("ABC.TO"), "a found symbol is kept");
        }
    }

    [Test]
    public async Task ASplitInTheRangeIsStoredAndAWarning()
    {
        this.yahoo.Charts[FundSymbol] = Chart("EUR", 25) with { Splits = [new StockSplit(Today, 2), new StockSplit(Today, 2)] };

        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var split = await context.Splits.SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Sources.Single(static source => source.Source == DataSource.Yahoo).Warnings, Is.EqualTo([$"{FundSymbol}: dělení akcií 2026-03-11 v poměru 2"]));
            Assert.That(new { split.AssetId, split.Day, split.Ratio }, Is.EqualTo(new { AssetId = this.fundId, Day = Today, Ratio = 2m }));
        }
    }

    [Test]
    public async Task AFailedCandidateEndsTheSearchWithoutKeepingASymbol()
    {
        await this.AddStockWithoutSymbol();

        this.yahoo.IsinOffers["US0000000001"] = ["ABC.TO", "ABC"];
        this.yahoo.Failures["ABC.TO"] = new HttpRequestException("Too Many Requests", inner: null, HttpStatusCode.TooManyRequests);
        this.yahoo.Charts["ABC"] = Chart("USD", 10);

        var item = await this.Download();

        await using var check = TestDatabase.CreateContext(this.connectionString);
        var stored = await check.Assets.SingleAsync(static asset => asset.Symbol == "ABC_US_EQ");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(stored.PriceSymbol, Is.Null, "the failed offer may be the right one");
            Assert.That(item.Sources.Single(static source => source.Source == DataSource.Yahoo).Warnings, Is.EqualTo(["ABC_US_EQ: HttpRequestException"]));
        }
    }

    [Test]
    public async Task AnUnexpectedFailureOfOneSourceIsRecordedAndTheOtherStillRuns()
    {
        this.cnb.Failure = new NotSupportedException("unexpected");

        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var cnbRun = await context.ImportRuns.SingleAsync(static run => run.Source == DataSource.Cnb);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((cnbRun.Outcome, cnbRun.Error), Is.EqualTo((ImportOutcome.Failed, nameof(NotSupportedException))));
            Assert.That(item.Sources.Single(static source => source.Source == DataSource.Yahoo).Outcome, Is.EqualTo(ImportOutcome.Succeeded));
        }
    }

    [Test]
    public async Task ABinanceLimitEndsItsRunAndAnUnknownSymbolOrNoPriceIsAWarning()
    {
        await this.AddCoin("XYZ", "XYZUSDT");
        await this.AddCoin("ZZZ", "ZZZUSDT");

        this.binance.Failures["XYZUSDT"] = new HttpRequestException("Too Many Requests", inner: null, HttpStatusCode.TooManyRequests);

        var item = await this.Download();
        var binanceRun = item.Sources.Single(static source => source.Source == DataSource.Binance);

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(binanceRun.Outcome, Is.EqualTo(ImportOutcome.SucceededWithWarnings));
            Assert.That(binanceRun.Warnings, Is.EqualTo(["Binance omezil dotazy; zbytek počká na další stažení"]));
            Assert.That(this.binance.Requests, Is.EqualTo([CoinSymbol, "XYZUSDT"]), "the limit ends the run");
            Assert.That(await context.Prices.CountAsync(price => price.AssetId == this.coinId), Is.EqualTo(2));
            Assert.That(item.Sources.Where(static source => source.Source != DataSource.Binance).Select(static source => source.Outcome), Is.All.EqualTo(ImportOutcome.Succeeded));
        }

        this.binance.Failures.Clear();
        this.binance.Closes["ZZZUSDT"] = [];

        var next = await this.Download(PriceDownloadTrigger.Manual);

        Assert.That(next.Sources.Single(static source => source.Source == DataSource.Binance).Warnings, Is.EqualTo(["XYZUSDT: Binance symbol nevede", "ZZZUSDT: Binance nemá ceny od 2026-03-03"]));
    }

    [Test]
    public async Task ACurrencyTheCnbDoesNotListIsAWarning()
    {
        this.cnb.Rates.RemoveAll(static rate => string.Equals(rate.CurrencyCode, "EUR", StringComparison.Ordinal));

        var item = await this.Download();

        Assert.That(item.Sources.Single(static source => source.Source == DataSource.Cnb).Warnings, Is.EqualTo(["ČNB nevede kurz EUR"]));
    }

    [Test]
    public async Task TheStateBeforeAnyDownloadHasNoRunAndNoNextDownload()
    {
        var state = await this.State();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                state.Sources.Select(static source => (source.Source, source.AssetCount, source.LastRun)),
                Is.EqualTo([(DataSource.Cnb, 2, (ImportRunItem?)null), (DataSource.Yahoo, 1, null), (DataSource.Binance, 1, null)]),
                "only held assets and their currencies count");
            Assert.That(state.IntervalMinutes, Is.EqualTo(60));
            Assert.That(state.NextDownload, Is.Null);
        }
    }

    [Test]
    public async Task TheStateNamesTheLastRunOfEachSourceAndTheNextDownload()
    {
        var started = this.clock.Now.UtcDateTime;

        this.yahoo.Charts[FundSymbol] = Chart("USD", 50);
        await this.Download();

        var state = await this.State();
        var yahooRun = state.Sources.Single(static source => source.Source == DataSource.Yahoo).LastRun;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(yahooRun?.Outcome, Is.EqualTo(ImportOutcome.Failed));
            Assert.That(yahooRun?.Warnings, Has.Count.EqualTo(1));
            Assert.That(state.NextDownload, Is.EqualTo(started + TimeSpan.FromHours(1)));
        }
    }

    private static PriceChart Chart(string currency, decimal todaysClose)
    {
        return new PriceChart(currency, [new DayClose(FirstEntry, 49), new DayClose(Today, todaysClose)], Splits: []);
    }

    private async Task<PriceDownloadItem> Download(PriceDownloadTrigger trigger = PriceDownloadTrigger.Scheduled)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var item = await this.Service(context).DownloadPrices(trigger, CancellationToken.None);

        this.clock.Now += TimeSpan.FromHours(1);

        return item;
    }

    private async Task AddStockWithoutSymbol()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var stock = new Asset { Kind = AssetKind.Stock, Symbol = "ABC_US_EQ", Isin = "US0000000001", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo };

        context.Assets.Add(stock);
        context.Transactions.Add(new Transaction
        {
            PortfolioId = await context.Portfolios.Select(static portfolio => portfolio.Id).SingleAsync(),
            Day = FirstEntry,
            Kind = TransactionKind.Buy,
            Entries = [new Entry { AssetId = Asset.UsdId, Quantity = -10 }, new Entry { Asset = stock, Quantity = 1 }],
        });

        await context.SaveChangesAsync();
    }

    private async Task AddCoin(string symbol, string priceSymbol)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var coin = new Asset { Kind = AssetKind.Crypto, Symbol = symbol, QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Binance, PriceSymbol = priceSymbol };

        context.Transactions.Add(new Transaction
        {
            PortfolioId = await context.Portfolios.Select(static portfolio => portfolio.Id).SingleAsync(),
            Day = FirstEntry,
            Kind = TransactionKind.Reward,
            Entries = [new Entry { Asset = coin, Quantity = 1 }],
        });

        await context.SaveChangesAsync();
    }

    private async Task AddImportRun(int newRows)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var now = this.clock.Now.UtcDateTime;

        context.ImportRuns.Add(new ImportRun { Source = DataSource.Portu, Started = now, Finished = now, Outcome = ImportOutcome.Succeeded, NewRows = newRows });
        await context.SaveChangesAsync();
    }

    private async Task<PriceDownloadStateItem> State()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await this.Service(context).GetPriceDownloadState(CancellationToken.None);
    }

    private PriceDownloadService Service(ApplicationDbContext context)
    {
        return new PriceDownloadService(context, new PostgresDistributedLock(context), this.cnb, this.yahoo, this.binance, Options.Create(new DownloadOptions()), this.clock, NullLogger<PriceDownloadService>.Instance);
    }
}
