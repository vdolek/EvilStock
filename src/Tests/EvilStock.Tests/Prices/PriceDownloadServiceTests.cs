using EvilBrains.EvilStock.Api.Contract.Prices;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace EvilBrains.EvilStock.Tests.Prices;

public class PriceDownloadServiceTests
{
    private const string FundSymbol = "EXW1.DE";

    private static readonly DateOnly FirstEntry = new(2026, 3, 10);

    private static readonly DateOnly Today = new(2026, 3, 11);

    private string connectionString = null!;

    private Guid fundId;

    private FakeCnbClient cnb = null!;

    private FakeYahooClient yahoo = null!;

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
        await context.ImportRuns.ExecuteDeleteAsync();

        this.cnb = new FakeCnbClient();
        this.cnb.Rates.AddRange(Enumerable.Range(0, 11).Select(static day => new CnbRate("EUR", new DateOnly(2026, 3, 1).AddDays(day), 25)));
        this.cnb.Rates.Add(new CnbRate("USD", new DateOnly(2026, 3, 10), 21));

        this.yahoo = new FakeYahooClient();
        this.yahoo.Charts[FundSymbol] = Chart("EUR", 50);
    }

    [Test]
    public async Task TheFirstDownloadStartsAWeekBeforeTheFirstEntryOfAHeldAsset()
    {
        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var eurDays = await context.Prices
            .Where(static price => price.AssetId == Asset.EurId)
            .Select(static price => price.Day)
            .ToListAsync();
        var runs = await context.ImportRuns
            .OrderBy(static run => run.Source)
            .Select(static run => new { run.Source, run.Outcome, run.NewRows })
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(this.yahoo.Requests, Is.EqualTo([(FundSymbol, new DateOnly(2026, 3, 3))]), "only the held fund, from a week before its first entry");
            Assert.That(this.cnb.Years, Is.EqualTo([2026]));
            Assert.That(eurDays.Min(), Is.EqualTo(new DateOnly(2026, 3, 3)), "the quote currency of the held fund, from a week before");
            Assert.That(runs.Select(static run => (run.Source, run.Outcome, run.NewRows)), Is.EqualTo([(DataSource.Cnb, ImportOutcome.Succeeded, 9), (DataSource.Yahoo, ImportOutcome.Succeeded, 2)]));
            Assert.That(item.Skipped, Is.False);
        }
    }

    [Test]
    public async Task TodaysPriceIsReplacedByTheNextDownload()
    {
        await this.Download();

        this.yahoo.Charts[FundSymbol] = Chart("EUR", 51);
        this.yahoo.Requests.Clear();

        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var close = await context.Prices
            .Where(price => price.AssetId == this.fundId && price.Day == Today)
            .Select(static price => price.Close)
            .SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(close, Is.EqualTo(51m));
            Assert.That(this.yahoo.Requests, Is.EqualTo([(FundSymbol, Today.AddDays(-7))]), "the next download starts a week before the last stored day");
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
    public async Task ADownloadWhileAnotherRunsIsSkipped()
    {
        await using var connection = new NpgsqlConnection(this.connectionString);
        await connection.OpenAsync();

        await using (var command = new NpgsqlCommand($"SELECT pg_advisory_lock({PriceDownloadService.LockKey})", connection))
            await command.ExecuteNonQueryAsync();

        var item = await this.Download();

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Skipped, Is.True);
            Assert.That(this.yahoo.Requests, Is.Empty);
            Assert.That(await context.ImportRuns.AnyAsync(), Is.False, "a skipped run leaves no record");
        }
    }

    private static PriceChart Chart(string currency, decimal todaysClose)
    {
        return new PriceChart(currency, [new DayClose(FirstEntry, 49), new DayClose(Today, todaysClose)], Split: false);
    }

    private async Task<PriceDownloadItem> Download()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var clock = new FixedClock(new DateTimeOffset(2026, 3, 11, 12, 0, 0, TimeSpan.Zero));
        var service = new PriceDownloadService(context, this.cnb, this.yahoo, clock, NullLogger<PriceDownloadService>.Instance);

        return await service.DownloadPrices(CancellationToken.None);
    }
}
