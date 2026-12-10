using System.Text;
using EvilBrains.EvilStock.Api.Contract.Revolut;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Revolut;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Revolut;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Revolut;

public class RevolutImportServiceTests
{
    private const string Buy = "BTC,Buy,0.001,\"2,000,000.00 CZK\",\"2,000.00 CZK\",30.00 CZK,\"Jan 3, 2024, 6:55:45 PM\"";

    private const string Reward = "XYZ,Staking reward,0.5,,,,\"Jan 4, 2024, 1:00:00 AM\"";

    private const string Stake = "BTC,Stake,0.0005,\"2,000,000.00 CZK\",\"1,000.00 CZK\",0.00 CZK,\"Jan 5, 2024, 1:00:00 AM\"";

    private const string ExchangeSell = "BTC,Sell,0.000985,\"2,000,000.00 CZK\",\"1,970.00 CZK\",20.00 CZK,\"Jan 7, 2024, 1:00:00 AM\"";

    private const string ExchangeBuy = "ETH,Buy,0.1,\"20,000.00 CZK\",\"2,000.00 CZK\",0.00 CZK,\"Jan 7, 2024, 1:00:00 AM\"";

    private const string Send = "BTC,Send,0.0005,\"2,000,000.00 CZK\",\"1,000.00 CZK\",10.00 CZK,\"Jan 6, 2024, 1:00:00 AM\"";

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("revolut_import");
    }

    [SetUp]
    public async Task ClearAccounts()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Entries.ExecuteDeleteAsync();
        await context.Transactions.ExecuteDeleteAsync();
        await context.RawRecords.ExecuteDeleteAsync();
        await context.ImportRuns.ExecuteDeleteAsync();
        await context.Portfolios.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
        await context.Assets
            .Where(static asset => asset.Id != Asset.CzkId && asset.Id != Asset.EurId && asset.Id != Asset.UsdId)
            .ExecuteDeleteAsync();
    }

    [Test]
    public async Task AnImportAddsThePortfolioCoinsAndTransactions()
    {
        var accountId = await this.CreateAccount(Platform.Revolut);

        var item = await this.Import(accountId, Buy, Reward, Stake);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var coins = await context.Assets
            .Where(static asset => asset.Kind == AssetKind.Crypto)
            .OrderBy(static asset => asset.Symbol)
            .Select(static asset => new { asset.Symbol, asset.PriceSource, asset.PriceSymbol, Quote = asset.QuoteAsset!.Symbol })
            .ToListAsync();
        var portfolios = await context.Portfolios
            .Select(static portfolio => portfolio.Name)
            .ToListAsync();
        var kinds = await context.Transactions
            .OrderBy(static transaction => transaction.Kind)
            .Select(static transaction => transaction.Kind)
            .ToListAsync();
        var records = await context.RawRecords.CountAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((item.NewRows, item.KnownRows, item.Outcome), Is.EqualTo((3, 0, ImportOutcome.Succeeded)));
            Assert.That(item.NewAssetsWithoutPriceSource, Is.EqualTo(["XYZ"]));
            Assert.That(portfolios.Order(StringComparer.Ordinal), Is.EqualTo(["BTC", "XYZ"]), "each coin has its portfolio");
            Assert.That(coins[0], Is.EqualTo(new { Symbol = "BTC", PriceSource = PriceSource.Yahoo, PriceSymbol = (string?)"BTC-USD", Quote = "USD" }));
            Assert.That(coins[1], Is.EqualTo(new { Symbol = "XYZ", PriceSource = PriceSource.None, PriceSymbol = (string?)null, Quote = "CZK" }));
            Assert.That(kinds, Is.EqualTo([TransactionKind.Deposit, TransactionKind.Buy, TransactionKind.Reward]));
            Assert.That(records, Is.EqualTo(3), "a row is kept once, also without a transaction");
        }
    }

    [Test]
    public async Task ARepeatedUploadAddsNothingAndAnOverlappingOneOnlyTheNewRows()
    {
        var accountId = await this.CreateAccount(Platform.Revolut);

        await this.Import(accountId, Buy, Stake);

        var repeated = await this.Import(accountId, Stake, Buy);
        var overlapping = await this.Import(accountId, Buy, Stake, Send);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var transactions = await context.Transactions.CountAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((repeated.NewRows, repeated.KnownRows), Is.EqualTo((0, 2)));
            Assert.That((overlapping.NewRows, overlapping.KnownRows), Is.EqualTo((1, 2)));
            Assert.That(transactions, Is.EqualTo(4), "a buy is two transactions, a send with a fee two");
        }
    }

    [Test]
    public async Task ARefusedFileStoresNothingButItsRun()
    {
        var accountId = await this.CreateAccount(Platform.Revolut);

        var result = await this.Service().ImportRevolut(accountId, Stream(Buy, "BTC,Airdrop,1,,,,\"Jan 4, 2024, 1:00:00 AM\""), CancellationToken.None);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns.SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value, Is.EqualTo(new RevolutImportRejection(3, "Neznámý typ řádku.")));
            Assert.That((run.Source, run.Outcome, run.Error), Is.EqualTo((DataSource.Revolut, ImportOutcome.Failed, "Řádek 3: Neznámý typ řádku.")));
            Assert.That(await context.Transactions.AnyAsync(), Is.False);
            Assert.That(await context.Portfolios.AnyAsync(), Is.False);
        }
    }

    [Test]
    public async Task AnAccountOfAnotherPlatformIsRefused()
    {
        var accountId = await this.CreateAccount(Platform.Portu);

        var result = await this.Service().ImportRevolut(accountId, Stream(Buy), CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(RevolutImportFailure.NotRevolutAccount));
    }

    [Test]
    public async Task ACoinBelowZeroIsAWarning()
    {
        var accountId = await this.CreateAccount(Platform.Revolut);

        var item = await this.Import(accountId, Send);

        Assert.That((item.Outcome, item.Warnings), Is.EqualTo((ImportOutcome.SucceededWithWarnings, (IReadOnlyList<string>)["BTC: BTC je 2024-01-06 v mínusu"])));
    }

    [Test]
    public async Task AnExchangeIsAPairedTransferBetweenThePortfoliosOfTheCoinsAndCanBeDeleted()
    {
        var accountId = await this.CreateAccount(Platform.Revolut);

        var item = await this.Import(accountId, Buy, ExchangeSell, ExchangeBuy);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var transferIn = await context.Transactions
            .Where(static transaction => transaction.Kind == TransactionKind.TransferIn)
            .Select(static transaction => new { Portfolio = transaction.Portfolio!.Name, Out = transaction.TransferOutTransaction!.Portfolio!.Name })
            .SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((item.Outcome, item.Warnings), Is.EqualTo((ImportOutcome.Succeeded, (IReadOnlyList<string>)[])), "the account holds no cash and no coin below zero");
            Assert.That(transferIn, Is.EqualTo(new { Portfolio = "ETH", Out = "BTC" }));
        }

        var service = new ImportRunService(context, new PostgresDistributedLock(context), new PortuTransferPairing(context), new CryptoTransferPairing(context), TimeProvider.System, NullLogger<ImportRunService>.Instance);

        Assert.That(await service.DeleteImportRun(item.ImportRunId, CancellationToken.None), Is.EqualTo(ImportRunDeleteOutcome.Deleted));
    }

    [Test]
    public async Task ADeletedUploadTakesItsRowsAndAnUploadAfterBringsThemAgain()
    {
        var accountId = await this.CreateAccount(Platform.Revolut);

        await this.Import(accountId, Buy);

        var second = await this.Import(accountId, Buy, Stake);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var service = new ImportRunService(context, new PostgresDistributedLock(context), new PortuTransferPairing(context), new CryptoTransferPairing(context), TimeProvider.System, NullLogger<ImportRunService>.Instance);

            Assert.That(await service.DeleteImportRun(second.ImportRunId, CancellationToken.None), Is.EqualTo(ImportRunDeleteOutcome.Deleted));
        }

        var again = await this.Import(accountId, Buy, Stake);

        Assert.That((again.NewRows, again.KnownRows), Is.EqualTo((1, 1)), "the stake came with the deleted upload");
    }

    private static MemoryStream Stream(params string[] rows)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(RevolutStatement.Header + "\n" + string.Join('\n', rows) + "\n"));
    }

    private RevolutImportService Service()
    {
        var context = TestDatabase.CreateContext(this.connectionString);

        return new RevolutImportService(context, new PostgresDistributedLock(context), new CryptoTransferPairing(context), new PriceDownloadSignal(), TimeProvider.System, NullLogger<RevolutImportService>.Instance);
    }

    private async Task<RevolutImportItem> Import(Guid accountId, params string[] rows)
    {
        var result = await this.Service().ImportRevolut(accountId, Stream(rows), CancellationToken.None);

        return (RevolutImportItem)result.Value;
    }

    private async Task<Guid> CreateAccount(Platform platform)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var account = new Account { Platform = platform, Name = "Main" };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account.Id;
    }
}
