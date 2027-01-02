using EvilBrains.EvilStock.Api.Contract.Benchmarks;
using EvilBrains.EvilStock.Business.Benchmarks;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Benchmarks;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;

namespace EvilBrains.EvilStock.Tests.Benchmarks;

public class BenchmarkServiceTests
{
    private static readonly DateOnly Sunday = new(2026, 1, 4);

    private static readonly DateOnly Monday = new(2026, 1, 5);

    private static readonly DateOnly Tuesday = new(2026, 1, 6);

    private string connectionString = null!;

    private Guid tagId;

    private Guid emptyTagId;

    private Guid unpricedTagId;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("benchmark_comparison");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        var account = new Account { Platform = Platform.Portu, Name = "Main" };
        var tagged = new Portfolio { Account = account, Name = "Tagged" };
        var other = new Portfolio { Account = account, Name = "Other" };
        var fund = new Asset { Kind = AssetKind.Fund, Symbol = "FUND", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Yahoo };
        var tag = new Tag { Name = "Tag" };
        var empty = new Portfolio { Account = account, Name = "Empty" };
        var emptyTag = new Tag { Name = "Empty" };
        var unpriced = new Portfolio { Account = account, Name = "Unpriced" };
        var coin = new Asset { Kind = AssetKind.Crypto, Symbol = "LUNA", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.None };
        var unpricedTag = new Tag { Name = "Unpriced" };

        context.Portfolios.AddRange(tagged, other, empty, unpriced);
        context.Tags.AddRange(tag, emptyTag);
        context.PortfolioTags.AddRange(new PortfolioTag { Tag = tag, Portfolio = tagged }, new PortfolioTag { Tag = emptyTag, Portfolio = empty });
        context.Assets.Add(coin);
        context.PortfolioTags.Add(new PortfolioTag { Tag = unpricedTag, Portfolio = unpriced });
        context.Transactions.Add(Transaction(unpriced, TransactionKind.Reward, (coin.Id, 5)));
        context.Prices.AddRange(
            new Price { Asset = fund, Day = Monday, Close = 100 },
            new Price { Asset = fund, Day = Tuesday, Close = 120 },
            new Price { AssetId = Asset.EurId, Day = Sunday, Close = 25 });
        context.Transactions.AddRange(
            Transaction(tagged, TransactionKind.Deposit, (Asset.CzkId, 1000)),
            Transaction(tagged, TransactionKind.Buy, (Asset.CzkId, -1000), (fund.Id, 10)),
            Transaction(other, TransactionKind.Deposit, (Asset.CzkId, 500)));
        context.BenchmarkValues.AddRange(
            new BenchmarkValue { Benchmark = Benchmark.Sp500, Day = Sunday, Value = 10 },
            new BenchmarkValue { Benchmark = Benchmark.Sp500, Day = Tuesday, Value = 11 },
            new BenchmarkValue { Benchmark = Benchmark.CzechInflation, Day = new DateOnly(2026, 1, 31), Value = 6 });

        await context.SaveChangesAsync();

        this.tagId = tag.Id;
        this.emptyTagId = emptyTag.Id;
        this.unpricedTagId = unpricedTag.Id;
    }

    [Test]
    public async Task ATagComparesOnlyItsPortfolios()
    {
        var item = await this.Compare([this.tagId], from: null);
        var result = item.Benchmarks.Single().Result!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Value, Is.EqualTo(1200m), "the other portfolio is not tagged");
            Assert.That(item.Days.Select(static day => day.Deposited), Is.EqualTo([1000m, 1000m]));
            Assert.That(result.Return, Is.EqualTo(0.1).Within(1e-12));
            Assert.That(result.ShadowValue, Is.EqualTo(1100m), "the deposit buys 4 units at 250 CZK");
            Assert.That(result.ValueDifference, Is.EqualTo(100m));
        }
    }

    [Test]
    public async Task AStartBeforeTheFirstTransactionStartsWithIt()
    {
        var item = await this.Compare([this.tagId], from: Monday.AddDays(-30));

        using (Assert.EnterMultipleScope())
        {
            Assert.That((item.Period.From, item.FirstDay), Is.EqualTo((Monday, (DateOnly?)Monday)));
            Assert.That(item.Benchmarks.Single().Result, Is.Not.Null, "the benchmark has a level on the day before the first transaction");
        }
    }

    [Test]
    public async Task ASelectionWithoutTransactionsHasNoFirstDay()
    {
        var item = await this.Compare([this.emptyTagId], from: null);

        Assert.That(item.FirstDay, Is.Null);
    }

    [Test]
    public async Task ABenchmarkWithoutDataHasNoComparison()
    {
        var item = await this.Compare([this.tagId], from: null, Benchmark.MsciWorld, Benchmark.Sp500);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Benchmarks.Select(static benchmark => benchmark.Benchmark), Is.EqualTo([Benchmark.MsciWorld, Benchmark.Sp500]), "the benchmarks keep the order asked");
            Assert.That((item.Benchmarks[0].FirstDay, item.Benchmarks[0].Result), Is.EqualTo(((DateOnly?)null, (BenchmarkResultItem?)null)));
            Assert.That((item.Benchmarks[1].FirstDay, item.Benchmarks[1].LastDay), Is.EqualTo(((DateOnly?)Sunday, (DateOnly?)Tuesday)));
        }
    }

    [Test]
    public async Task InflationCountsTheMonthThePeriodEndsIn()
    {
        var item = await this.Compare([this.tagId], from: null, Benchmark.CzechInflation);

        // From Sunday the 4th to Tuesday the 6th of a month of 31 days with a change of 6 %.
        Assert.That(item.Benchmarks.Single().Result?.Return, Is.EqualTo(Math.Pow(1.06, 2d / 31) - 1).Within(1e-12));
    }

    [Test]
    public async Task AHoldingWithoutAPriceIsListed()
    {
        var priced = await this.Compare([this.tagId], from: null);
        var unpriced = await this.Compare([this.unpricedTagId], from: null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(priced.AssetsWithoutPrice, Is.Empty);
            Assert.That(unpriced.AssetsWithoutPrice, Is.EqualTo(["LUNA"]));
        }
    }

    private static Transaction Transaction(Portfolio portfolio, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return new Transaction
        {
            Portfolio = portfolio,
            Day = Monday,
            Kind = kind,
            Entries = entries.Select(static entry => new Entry { AssetId = entry.AssetId, Quantity = entry.Quantity }).ToList(),
        };
    }

    private async Task<BenchmarkComparisonItem> Compare(Guid[] tagIds, DateOnly? from, params Benchmark[] benchmarks)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new BenchmarkService(context, TimeProvider.System);
        IReadOnlyList<Benchmark> chosen = benchmarks.Length > 0 ? benchmarks : [Benchmark.Sp500];

        var result = await service.GetBenchmarkComparison(new SelectionQuery(PortfolioIds: null, tagIds, Untagged: false, AllTags: false), from, Tuesday, chosen, CancellationToken.None);

        return (BenchmarkComparisonItem)result.Value;
    }
}
