using System.Net;
using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Business.Benchmarks;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Trading212;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Benchmarks;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Domain.Prices.Cnb;
using EvilBrains.EvilStock.Domain.Shares;
using EvilBrains.EvilStock.Domain.Users;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Prices.Cnb;
using EvilBrains.EvilStock.Tests.Prices.Csu;
using EvilBrains.EvilStock.Tests.Prices.Yahoo;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.Prices;

public class PriceDownloadServiceTests
{
    private const string FundSymbol = "EXW1.DE";

    private static readonly DateOnly FirstEntry = new(2026, 3, 10);

    private static readonly DateOnly Today = new(2026, 3, 11);

    private string connectionString = null!;

    private Guid fundId;

    private FakeCnbClient cnb = null!;

    private FakeCsuClient csu = null!;

    private FakeYahooClient yahoo = null!;

    private FixedClock clock = null!;

    private Trading212DownloadSignal trading212Downloads = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("price_download");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        var fund = new Asset { Kind = AssetKind.Fund, Symbol = "SX5EEX GY", QuoteAssetId = Asset.EurId, PriceSource = PriceSource.Yahoo, PriceSymbol = FundSymbol };
        var portfolio = new Portfolio { Name = "Main", Account = new Account { Platform = Platform.Portu, Name = "Main" } };

        context.Assets.AddRange(fund, new Asset { Kind = AssetKind.Fund, Symbol = "UNHELD", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo });
        context.Transactions.Add(new Transaction
        {
            Portfolio = portfolio,
            Day = FirstEntry,
            Kind = TransactionKind.Buy,
            Entries = [new Entry { AssetId = Asset.EurId, Quantity = -100 }, new Entry { Asset = fund, Quantity = 2 }],
        });

        await context.SaveChangesAsync();

        this.fundId = fund.Id;
    }

    [SetUp]
    public async Task ClearPrices()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Prices.ExecuteDeleteAsync();
        await context.Splits.ExecuteDeleteAsync();
        await context.BenchmarkValues.ExecuteDeleteAsync();
        await context.ImportRuns.ExecuteDeleteAsync();
        await context.Transactions.Where(static transaction => transaction.Entries.Any(static entry => entry.Asset!.Kind == AssetKind.Stock)).ExecuteDeleteAsync();
        await context.Assets.Where(static asset => asset.Kind == AssetKind.Stock).ExecuteDeleteAsync();
        await context.Assets.ExecuteUpdateAsync(static setters => setters.SetProperty(static asset => asset.Name, (string?)null));

        this.cnb = new FakeCnbClient();
        this.cnb.Rates.AddRange(Enumerable.Range(0, 11).Select(static day => new CnbRate("EUR", new DateOnly(2026, 3, 1).AddDays(day), 25)));
        this.cnb.Rates.Add(new CnbRate("USD", new DateOnly(2026, 3, 10), 21));
        this.cnb.RepoRates.Add(new DayClose(new DateOnly(2025, 5, 9), 3.5m));

        this.csu = new FakeCsuClient();
        this.csu.Changes.Add(new DayClose(new DateOnly(2026, 2, 28), 0.3m));

        this.clock = new FixedClock(new DateTimeOffset(2026, 3, 11, 12, 0, 0, TimeSpan.Zero));
        this.yahoo = new FakeYahooClient();
        this.yahoo.Charts[FundSymbol] = Chart("EUR", 50);

        foreach (var benchmark in BenchmarkSymbols.Priced)
            this.yahoo.Charts[BenchmarkSymbols.YahooOrDefault(benchmark)!] = BenchmarkChart("EUR");

        this.trading212Downloads = new Trading212DownloadSignal();
    }

    [Test]
    public async Task ADownloadStoresEverySourceAndRecordsItsRuns()
    {
        (DataSource, ImportOutcome, int)[] expected = [(DataSource.Cnb, ImportOutcome.Succeeded, 12), (DataSource.Yahoo, ImportOutcome.Succeeded, 12), (DataSource.Csu, ImportOutcome.Succeeded, 1)];

        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var runs = await context.ImportRuns
            .OrderBy(static run => run.Source)
            .Select(static run => new { run.Source, run.Outcome, run.NewRows })
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(this.cnb.Years, Is.EqualTo([2025, 2026]), "rates from a week before 1 January of the first transaction's year");
            Assert.That(runs.Select(static run => (run.Source, run.Outcome, run.NewRows)), Is.EqualTo(expected), "the ČNB run also stores the repo rate, the Yahoo run the benchmark funds");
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
    public async Task TheNameTheSourceGivesIsKeptAndAnAnswerWithoutOneLeavesIt()
    {
        this.yahoo.Charts[FundSymbol] = Chart("EUR", 50) with { Name = "Example Euro Stocks UCITS ETF" };
        await this.Download();

        this.yahoo.Charts[FundSymbol] = Chart("EUR", 51);
        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var name = await context.Assets
            .Where(asset => asset.Id == this.fundId)
            .Select(static asset => asset.Name)
            .SingleAsync();

        Assert.That(name, Is.EqualTo("Example Euro Stocks UCITS ETF"));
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
            Assert.That(yahooRun.Outcome, Is.EqualTo(ImportOutcome.Failed), "the benchmark funds do not make a run without asset prices succeed");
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
    public async Task AnIbiEntryMakesTheDownloadPendingUntilOneRuns()
    {
        await this.Download();
        var before = (await this.State()).Pending;

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var vesting = new Transaction
            {
                Portfolio = new Portfolio { Name = "ACME", Account = new Account { Platform = Platform.EmployeeShares, Name = "Shares " + Guid.NewGuid() } },
                Day = FirstEntry,
                Kind = TransactionKind.Vesting,
                Entries = [new Entry { Asset = new Asset { Kind = AssetKind.Stock, Symbol = "ACME", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo }, Quantity = 1 }],
            };

            context.Transactions.Add(vesting);
            await context.SaveChangesAsync();
            await context.Transactions
                .Where(transaction => transaction.Id == vesting.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static transaction => transaction.Created, this.clock.Now.UtcDateTime));
        }

        var pending = (await this.State()).Pending;

        await this.Download();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(before, Is.False);
            Assert.That(pending, Is.True, "an entry by hand has no import run");
            Assert.That((await this.State()).Pending, Is.False, "the download after the entry clears pending");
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
                new ImportRun { Source = DataSource.Yahoo, Started = start.AddSeconds(20), Finished = start.AddSeconds(30), Outcome = ImportOutcome.Succeeded });

            await context.SaveChangesAsync();
        }

        Assert.That((await this.State()).Pending, Is.True, "the download listed its assets before the import ended");
    }

    [Test]
    public async Task ADownloadWhileAnotherRunsIsSkipped()
    {
        await using var other = TestDatabase.CreateContext(this.connectionString);
        await using var held = await new PostgresDistributedLock(other, TestUserContext.Default()).TryAcquire(LockName.PriceDownload, CancellationToken.None);

        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Skipped, Is.True);
            Assert.That(this.yahoo.Requests, Is.Empty);
            Assert.That(await context.ImportRuns.AnyAsync(CancellationToken.None), Is.False, "a skipped run leaves no record");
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
            Assert.That(this.trading212Downloads.IsRunning(TestUserContext.DefaultUserId), Is.True, "a new split asks for a Trading 212 download");
        }
    }

    [Test]
    public async Task OnlyANewSplitOrTheFirstPricesAskForATrading212Download()
    {
        this.yahoo.Charts[FundSymbol] = Chart("EUR", 25) with { Splits = [new StockSplit(Today, 2)] };

        await this.Download();

        var firstPrices = this.trading212Downloads.IsRunning(TestUserContext.DefaultUserId);

        this.trading212Downloads = new Trading212DownloadSignal();

        await this.Download(PriceDownloadTrigger.Manual);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(firstPrices, Is.True, "the first prices of an asset ask for a Trading 212 download");
            Assert.That(this.trading212Downloads.IsRunning(TestUserContext.DefaultUserId), Is.False, "only a new split or the first prices ask for a Trading 212 download");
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
    public async Task ASourceThatFailsAsAWholeKeepsTheStatusItAnswered()
    {
        this.csu.Failure = new HttpRequestException("forbidden", inner: null, HttpStatusCode.Forbidden);

        await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns.SingleAsync(static run => run.Source == DataSource.Csu);

        Assert.That((run.Outcome, run.HttpStatus), Is.EqualTo((ImportOutcome.Failed, 403)));
    }

    [Test]
    public async Task ACurrencyTheCnbDoesNotListIsAWarning()
    {
        this.cnb.Rates.RemoveAll(static rate => string.Equals(rate.CurrencyCode, "EUR", StringComparison.Ordinal));

        var item = await this.Download();

        Assert.That(item.Sources.Single(static source => source.Source == DataSource.Cnb).Warnings, Is.EqualTo(["ČNB nevede kurz EUR"]));
    }

    [Test]
    public async Task ARateAfterAYearThatFailedWaitsForTheNextDownload()
    {
        await this.AddUsdStock(new DateOnly(2024, 6, 3));
        this.cnb.Rates.AddRange([new CnbRate("USD", new DateOnly(2024, 6, 3), 23), new CnbRate("USD", new DateOnly(2025, 6, 3), 22)]);
        this.cnb.FailingYears.Add(2025);

        var failed = await this.Download();
        var usdAfterFailure = await this.StoredDays(Asset.UsdId);
        var eurAfterFailure = await this.StoredDays(Asset.EurId);

        this.cnb.FailingYears.Clear();
        await this.Download(PriceDownloadTrigger.Manual);

        var usd = await this.StoredDays(Asset.UsdId);
        var cnbRun = failed.Sources.Single(static source => source.Source == DataSource.Cnb);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(usdAfterFailure, Is.EqualTo([new DateOnly(2024, 6, 3)]), "no rate is stored past the failed year");
            Assert.That(eurAfterFailure, Is.Empty, "the benchmark funds need EUR from the first transaction, before the failed year");
            Assert.That(cnbRun.Outcome, Is.EqualTo(ImportOutcome.SucceededWithWarnings));
            Assert.That(cnbRun.Warnings, Is.EqualTo(["ČNB, rok 2025: HttpRequestException"]));
            Assert.That(usd, Is.EqualTo([new DateOnly(2024, 6, 3), new DateOnly(2025, 6, 3), new DateOnly(2026, 3, 10)]), "the next download fills the failed year");
        }
    }

    [Test]
    public async Task TheStateBeforeAnyDownloadHasNoRunAndNoNextDownload()
    {
        (DataSource, int, ImportRunItem?)[] expected = [(DataSource.Cnb, 1, null), (DataSource.Csu, 0, null), (DataSource.Yahoo, 1, null)];

        var state = await this.State();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(state.Sources.Select(static source => (source.Source, source.AssetCount, source.LastRun)), Is.EqualTo(expected), "only held assets and their currencies count");
            Assert.That(state.Sources.Select(static source => source.BenchmarkCount), Is.EqualTo([1, 1, 5]));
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

    [Test]
    public async Task TheBenchmarkFundsAreDownloadedFromTheFirstTransactionThenFromTheLastStoredDay()
    {
        await this.Download();

        var first = this.yahoo.Requests.Single(static request => string.Equals(request.Symbol, "SXR8.DE", StringComparison.Ordinal)).From;

        this.yahoo.Requests.Clear();
        await this.Download(PriceDownloadTrigger.Manual);

        var next = this.yahoo.Requests.Single(static request => string.Equals(request.Symbol, "SXR8.DE", StringComparison.Ordinal)).From;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first, Is.EqualTo(FirstEntry.AddDays(-7)), "the first download reaches a week before the first transaction");
            Assert.That(next, Is.EqualTo(Today.AddDays(-7)), "the next download reaches a week before the last stored day");
            Assert.That(await this.BenchmarkDays(Benchmark.Sp500), Is.EqualTo([FirstEntry.AddDays(-7), Today]));
        }
    }

    [Test]
    public async Task AFundWithoutACloseAWeekBeforeTheFirstTransactionIsNextDownloadedFromTheLastStoredDay()
    {
        this.yahoo.Charts["SXR8.DE"] = new PriceChart("EUR", [new DayClose(FirstEntry.AddDays(-4), 98), new DayClose(Today, 100)], Splits: []);

        await this.Download();
        this.yahoo.Requests.Clear();
        await this.Download(PriceDownloadTrigger.Manual);

        var next = this.yahoo.Requests.Single(static request => string.Equals(request.Symbol, "SXR8.DE", StringComparison.Ordinal)).From;

        Assert.That(next, Is.EqualTo(Today.AddDays(-7)), "a close before the first transaction covers the comparison");
    }

    [Test]
    public async Task EuroRatesStoredFromTheFirstTransactionAreDownloadedFromJanuary()
    {
        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            context.Prices.AddRange(new Price { AssetId = Asset.EurId, Day = FirstEntry, Close = 25 }, new Price { AssetId = Asset.EurId, Day = Today, Close = 25 });
            await context.SaveChangesAsync();
        }

        this.cnb.Rates.Add(new CnbRate("EUR", new DateOnly(2026, 1, 2), 24));

        await this.Download();

        var days = await this.StoredDays(Asset.EurId);

        Assert.That(days[0], Is.EqualTo(new DateOnly(2026, 1, 2)), "the uniform tax rate needs every month-end rate of the first transaction's year");
    }

    [Test]
    public async Task ABenchmarkFundInAnotherCurrencyIsNotStored()
    {
        this.yahoo.Charts["SXR8.DE"] = BenchmarkChart("USD");

        var item = await this.Download();
        var yahooRun = item.Sources.Single(static source => source.Source == DataSource.Yahoo);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.BenchmarkDays(Benchmark.Sp500), Is.Empty);
            Assert.That(await this.BenchmarkDays(Benchmark.MsciWorld), Is.EqualTo([FirstEntry.AddDays(-7), Today]));
            Assert.That(yahooRun.Warnings, Is.EqualTo(["SXR8.DE: cena v USD, srovnání počítá s EUR; nic se neuložilo"]));
        }
    }

    [Test]
    public async Task AFailureOfTheCsuLeavesTheOtherSourcesSucceeded()
    {
        this.csu.Failure = new HttpRequestException("unreachable");

        var item = await this.Download();

        (DataSource, ImportOutcome)[] expected = [(DataSource.Cnb, ImportOutcome.Succeeded), (DataSource.Csu, ImportOutcome.Failed), (DataSource.Yahoo, ImportOutcome.Succeeded)];

        Assert.That(item.Sources.Select(static source => (source.Source, source.Outcome)), Is.EqualTo(expected));
    }

    [Test]
    public async Task TheCnbRunFailsWhenNoYearOfRatesComesEvenWithTheRepoRates()
    {
        this.cnb.FailingYears.UnionWith(Enumerable.Range(2000, 31));

        var item = await this.Download();
        var cnbRun = item.Sources.Single(static source => source.Source == DataSource.Cnb);

        Assert.That(cnbRun.Outcome, Is.EqualTo(ImportOutcome.Failed), "the repo rates do not make a run without rates succeed");
    }

    [Test]
    public async Task AFailureOfTheRepoRatesIsAWarningOfTheCnbRun()
    {
        this.cnb.RepoFailure = new HttpRequestException("unreachable");

        var item = await this.Download();
        var cnbRun = item.Sources.Single(static source => source.Source == DataSource.Cnb);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(cnbRun.Outcome, Is.EqualTo(ImportOutcome.SucceededWithWarnings));
            Assert.That(cnbRun.Warnings, Is.EqualTo(["ČNB, repo sazba: HttpRequestException"]));
        }
    }

    [Test]
    public async Task OnlyAChangedValueOfTheIndexIsWrittenAndItsRunMakesNoDownloadDue()
    {
        await this.Download();

        var pending = (await this.State()).Pending;

        this.csu.Changes[0] = this.csu.Changes[0] with { Close = 0.4m };
        this.csu.Changes.Add(new DayClose(new DateOnly(2026, 1, 31), 0.1m));

        var again = await this.Download(PriceDownloadTrigger.Manual);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(pending, Is.False, "a ČSÚ run with new rows is no import");
            Assert.That(again.Sources.Single(static source => source.Source == DataSource.Csu).NewRows, Is.EqualTo(1), "a changed month is rewritten, not added");
            Assert.That(await this.BenchmarkDays(Benchmark.CzechInflation), Is.EqualTo([new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28)]));
        }
    }

    [Test]
    public async Task AUserSeesNoWarningOfAnotherUsersAsset()
    {
        var connection = await TestDatabase.CreateMigratedDatabase("price_download_users");
        var otherId = Guid.CreateVersion7();
        var other = new TestUserContext(otherId);

        await TestDatabase.AddUser(connection, otherId, "other@example.com");

        await using (var context = TestDatabase.CreateContext(connection, other))
        {
            context.Transactions.Add(new Transaction
            {
                Portfolio = new Portfolio { Name = "Other", Account = new Account { Platform = Platform.Portu, Name = "Other" } },
                Day = FirstEntry,
                Kind = TransactionKind.Buy,
                Entries =
                [
                    new Entry { AssetId = Asset.UsdId, Quantity = -10 },
                    new Entry { Asset = new Asset { Kind = AssetKind.Stock, Symbol = "OTHER", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo, PriceSymbol = "OTHER" }, Quantity = 1 },
                ],
            });
            await context.SaveChangesAsync();
        }

        var user = TestUserContext.Default();

        await using (var context = TestDatabase.CreateContext(connection, user))
        {
            context.Transactions.Add(new Transaction
            {
                Portfolio = new Portfolio { Name = "Old", Account = new Account { Platform = Platform.Portu, Name = "Old" } },
                Day = new DateOnly(2015, 6, 1),
                Kind = TransactionKind.Deposit,
                Entries = [new Entry { AssetId = Asset.EurId, Quantity = 10 }],
            });
            await context.SaveChangesAsync();
        }

        this.yahoo.Failures["OTHER"] = new HttpRequestException("Too Many Requests", inner: null, HttpStatusCode.TooManyRequests);
        this.cnb.FailingYears.Add(2015);

        await using var userContext = TestDatabase.CreateContext(connection, user);
        var item = await this.Service(userContext, user).DownloadPrices(PriceDownloadTrigger.Manual, CancellationToken.None);

        await using var otherContext = TestDatabase.CreateContext(connection, other);
        var ownRun = await userContext.ImportRuns.SingleAsync(static run => run.Source == DataSource.Yahoo);
        var otherRun = await otherContext.ImportRuns.SingleAsync(static run => run.Source == DataSource.Yahoo);
        var ownCnbRun = await userContext.ImportRuns.SingleAsync(static run => run.Source == DataSource.Cnb);
        var otherCnbRun = await otherContext.ImportRuns.SingleAsync(static run => run.Source == DataSource.Cnb);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Sources.Single(static source => source.Source == DataSource.Yahoo).Warnings, Is.Empty, "the answer holds only the user's assets");
            Assert.That(ownRun.Warnings, Is.Null, "the user's run holds only the user's assets");
            Assert.That(ownRun.Outcome, Is.EqualTo(ImportOutcome.Succeeded));
            Assert.That(otherRun.Warnings, Is.EqualTo("OTHER: HttpRequestException"));
            Assert.That(otherRun.Outcome, Is.EqualTo(ImportOutcome.Failed), "no asset of the other user was priced");
            Assert.That((ownRun.HttpStatus, otherRun.HttpStatus), Is.EqualTo(((int?)null, (int?)429)), "only a failed run keeps a status");
            Assert.That(ownCnbRun.Warnings, Does.Contain("ČNB, rok 2015"));
            Assert.That(otherCnbRun.Warnings ?? "", Does.Not.Contain("2015"), "a year before the user's first transaction is not theirs");
        }
    }

    [Test]
    public async Task ADownloadBooksASplitToEmployeeSharesOnce()
    {
        var connection = await TestDatabase.CreateMigratedDatabase("price_download_shares");

        await using (var context = TestDatabase.CreateContext(connection))
        {
            var share = new Asset { Kind = AssetKind.Stock, Symbol = "SHARE", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo, PriceSymbol = "SHARE" };

            context.Transactions.Add(new Transaction
            {
                Portfolio = new Portfolio { Name = "SHARE", Account = new Account { Platform = Platform.EmployeeShares, Name = "Employer", ShareAsset = share } },
                Day = FirstEntry,
                Kind = TransactionKind.Vesting,
                Entries = [new Entry { Asset = share, Quantity = 10 }],
            });
            await context.SaveChangesAsync();
        }

        this.yahoo.Charts["SHARE"] = Chart("USD", 10) with { Splits = [new StockSplit(Today, 2)] };

        for (var download = 0; download < 2; download++)
        {
            var nobody = new TestUserContext();
            await using var context = TestDatabase.CreateContext(connection, nobody);

            await this.Service(context, nobody).DownloadPrices(PriceDownloadTrigger.Manual, CancellationToken.None);
        }

        await using var check = TestDatabase.CreateContext(connection);
        var splits = await check.Entries
            .Where(static entry => entry.Transaction!.Kind == TransactionKind.StockSplit)
            .Select(static entry => new ShareChange(entry.Transaction!.Day, entry.Quantity))
            .ToListAsync();
        var firstStarted = await check.ImportRuns
            .IgnoreQueryFilters([ApplicationDbContext.UserFilter])
            .Where(static run => run.Source == DataSource.Cnb)
            .MinAsync(static run => run.Started);
        var created = await check.Transactions
            .Where(static transaction => transaction.Kind == TransactionKind.StockSplit)
            .Select(static transaction => transaction.Created)
            .SingleAsync();
        var warnings = await check.ImportRuns
            .Where(static run => run.Source == DataSource.Yahoo)
            .Select(static run => run.Warnings)
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(splits, Is.EqualTo([new ShareChange(Today, 10)]));
            Assert.That(created, Is.EqualTo(firstStarted), "a booked split asks for no further download");
            Assert.That(warnings.Count(static warning => warning?.Contains("se zapsalo", StringComparison.Ordinal) == true), Is.EqualTo(1), "only the run that books a split says so");
        }
    }

    [Test]
    public async Task ADownloadLeavesOutAReverseSplitThatWouldLeaveASaleShortAndWarns()
    {
        var connection = await TestDatabase.CreateMigratedDatabase("price_download_short");

        await using (var context = TestDatabase.CreateContext(connection))
        {
            var share = new Asset { Kind = AssetKind.Stock, Symbol = "SHARE", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo, PriceSymbol = "SHARE" };
            var portfolio = new Portfolio { Name = "SHARE", Account = new Account { Platform = Platform.EmployeeShares, Name = "Employer", ShareAsset = share } };

            context.Transactions.AddRange(
                new Transaction { Portfolio = portfolio, Day = FirstEntry, Kind = TransactionKind.Vesting, Entries = [new Entry { Asset = share, Quantity = 10 }] },
                new Transaction { Portfolio = portfolio, Day = Today, Kind = TransactionKind.Sell, Entries = [new Entry { Asset = share, Quantity = -8 }] });
            await context.SaveChangesAsync();
        }

        this.yahoo.Charts["SHARE"] = Chart("USD", 10) with { Splits = [new StockSplit(Today, 0.25m)] };

        var nobody = new TestUserContext();

        await using (var context = TestDatabase.CreateContext(connection, nobody))
            await this.Service(context, nobody).DownloadPrices(PriceDownloadTrigger.Manual, CancellationToken.None);

        await using var check = TestDatabase.CreateContext(connection);
        var warnings = await check.ImportRuns
            .Where(static run => run.Source == DataSource.Yahoo)
            .Select(static run => run.Warnings)
            .SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await check.Transactions.CountAsync(static transaction => transaction.Kind == TransactionKind.StockSplit), Is.Zero);
            Assert.That(warnings, Does.Contain("se nezapsalo"));
        }
    }

    private static PriceChart BenchmarkChart(string currency)
    {
        return new PriceChart(currency, [new DayClose(FirstEntry.AddDays(-7), 98), new DayClose(Today, 100)], Splits: []);
    }

    private static PriceChart Chart(string currency, decimal todaysClose)
    {
        return new PriceChart(currency, [new DayClose(FirstEntry, 49), new DayClose(Today, todaysClose)], Splits: []);
    }

    private async Task<PriceDownloadItem> Download(PriceDownloadTrigger trigger = PriceDownloadTrigger.Scheduled)
    {
        // As the worker runs it: as no user, pricing the assets of every user.
        var nobody = new TestUserContext();
        await using var context = TestDatabase.CreateContext(this.connectionString, nobody);
        var item = await this.Service(context, nobody).DownloadPrices(trigger, CancellationToken.None);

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

    private async Task AddUsdStock(DateOnly day)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var stock = new Asset { Kind = AssetKind.Stock, Symbol = "USD_STOCK", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.None };

        context.Assets.Add(stock);
        context.Transactions.Add(new Transaction
        {
            PortfolioId = await context.Portfolios
                .Where(static portfolio => portfolio.Name == "Main")
                .Select(static portfolio => portfolio.Id)
                .SingleAsync(),
            Day = day,
            Kind = TransactionKind.Buy,
            Entries = [new Entry { AssetId = Asset.UsdId, Quantity = -10 }, new Entry { Asset = stock, Quantity = 1 }],
        });

        await context.SaveChangesAsync();
    }

    private async Task<List<DateOnly>> StoredDays(Guid assetId)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await context.Prices
            .Where(price => price.AssetId == assetId)
            .Select(static price => price.Day)
            .OrderBy(static day => day)
            .ToListAsync();
    }

    private async Task<List<DateOnly>> BenchmarkDays(Benchmark benchmark)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await context.BenchmarkValues
            .Where(value => value.Benchmark == benchmark)
            .Select(static value => value.Day)
            .OrderBy(static day => day)
            .ToListAsync();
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
        var user = TestUserContext.Default();
        await using var context = TestDatabase.CreateContext(this.connectionString, user);

        return await this.Service(context, user).GetPriceDownloadState(CancellationToken.None);
    }

    private PriceDownloadService Service(ApplicationDbContext context, IUserContext userContext)
    {
        var benchmarks = new BenchmarkDownloader(context, this.cnb, this.csu, this.yahoo);

        var locks = new PostgresDistributedLock(context, new TestUserContext());

        return new PriceDownloadService(context, locks, this.cnb, this.yahoo, benchmarks, this.trading212Downloads, userContext, Options.Create(new DownloadOptions()), this.clock, NullLogger<PriceDownloadService>.Instance);
    }
}
