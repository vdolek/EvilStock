using System.Text;
using EvilBrains.EvilStock.Api.Contract.Trezor;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Revolut;
using EvilBrains.EvilStock.Business.Trezor;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Revolut;
using EvilBrains.EvilStock.Domain.Trezor;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.ImportRuns;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Trezor;

public class TrezorImportServiceTests
{
    // 2026-01-05 12:00 UTC.
    private const string Received = "1767614400,,,RECV,aa01,,,own1,,0.5,BTC,,";

    private const string Sent = "1767700800,,,SENT,aa02,0.0001,BTC,other,,0.2,BTC,,";

    private const string Token = "1767614400,,,RECV,aa03,,,own1,,1000,FREE,,";

    private const string FromRevolut = "1767614400,,,RECV,aa04,,,own1,,0.001,BTC,,";

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("trezor_import");
    }

    [SetUp]
    public async Task ClearAccounts()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Transactions
            .Where(static transaction => transaction.TransferOutTransactionId != null)
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static transaction => transaction.TransferOutTransactionId, (Guid?)null));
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
    public async Task AnUploadAddsTheCoinPortfoliosAndAnotherOnlyTheNewTransactions()
    {
        var accountId = await this.CreateAccount(Platform.Trezor, "Wallet");

        var first = await this.Import(accountId, [Received, Token]);
        var second = await this.Import(accountId, [Received, Sent], [Received]);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var held = await context.Entries.SumAsync(static entry => entry.Quantity);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((first.NewTransactions, first.NewPortfolios, first.NewAssets, first.SkippedTokens), Is.EqualTo((1, (IReadOnlyList<string>)["BTC"], (IReadOnlyList<string>)["BTC"], (IReadOnlyList<string>)["FREE"])));
            Assert.That((second.NewTransactions, second.KnownTransactions), Is.EqualTo((2, 1)), "the send and its fee are new");
            Assert.That(held, Is.EqualTo(0.2999m));
            Assert.That(second.UnpairedTransfers.Select(static transfer => transfer.Kind), Is.EqualTo([TransactionKind.TransferIn, TransactionKind.TransferOut]));
        }
    }

    [Test]
    public async Task ARefusedFileStoresNothingAndNamesTheFile()
    {
        var accountId = await this.CreateAccount(Platform.Trezor, "Wallet");

        var result = await this.Service().ImportTrezor(
            accountId,
            [new TrezorFile("btc.csv", Stream(Received)), new TrezorFile("eth.csv", Stream("1767614400,,,JOINT,aa09,,,own1,,1,ETH,,"))],
            CancellationToken.None);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns.SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value, Is.EqualTo(new TrezorImportRejection("eth.csv", 2, "Neznámý typ transakce.")));
            Assert.That((run.Source, run.Outcome, run.Error), Is.EqualTo((DataSource.Trezor, ImportOutcome.Failed, "eth.csv, řádek 2: Neznámý typ transakce.")));
            Assert.That(await context.Transactions.AnyAsync(), Is.False, "no file is stored");
        }
    }

    [Test]
    public async Task ASendFromRevolutPairsWithTheArrivalAndPairsAgainAfterTheDeletion()
    {
        var revolutId = await this.CreateAccount(Platform.Revolut, "Revolut");
        var trezorId = await this.CreateAccount(Platform.Trezor, "Wallet");

        await this.ImportRevolut(revolutId, "BTC,Buy,0.002,\"2,000,000.00 CZK\",\"4,000.00 CZK\",0.00 CZK,\"Jan 4, 2026, 1:00:00 PM\"", "BTC,Send,0.001,\"2,000,000.00 CZK\",\"2,000.00 CZK\",0.00 CZK,\"Jan 5, 2026, 1:00:00 PM\"");

        var first = await this.Import(trezorId, [FromRevolut]);
        var again = await this.Import(trezorId, [FromRevolut, Received]);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var service = ImportRunServices.Create(context);

            await service.DeleteImportRun(again.ImportRunId, CancellationToken.None);
            await service.DeleteImportRun(first.ImportRunId, CancellationToken.None);
        }

        var reloaded = await this.Import(trezorId, [FromRevolut]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.PairedTransfers, Is.EqualTo(1));
            Assert.That(first.UnpairedTransfers, Is.Empty);
            Assert.That(reloaded.PairedTransfers, Is.EqualTo(1), "the send waited for the arrival again");
        }
    }

    [Test]
    public async Task AnAccountOfAnotherPlatformIsRefused()
    {
        var accountId = await this.CreateAccount(Platform.Revolut, "Revolut");

        var result = await this.Service().ImportTrezor(accountId, [new TrezorFile("btc.csv", Stream(Received))], CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(TrezorImportFailure.NotTrezorAccount));
    }

    private static MemoryStream Stream(params string[] rows)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(TrezorExport.Header + "\n" + string.Join('\n', rows)));
    }

    private TrezorImportService Service()
    {
        var context = TestDatabase.CreateContext(this.connectionString);

        return new TrezorImportService(
            context,
            new PostgresDistributedLock(context, TestUserContext.Default()),
            new TrezorLedger(context),
            new CryptoTransferPairing(context),
            new AnyCoinPurchasePairing(context),
            new ImportRunRecorder(context, TestUserContext.Default(), new PriceDownloadSignal(), TimeProvider.System),
            TimeProvider.System,
            NullLogger<TrezorImportService>.Instance);
    }

    private async Task<TrezorImportItem> Import(Guid accountId, params string[][] files)
    {
        var uploaded = files.Select(static (rows, index) => new TrezorFile(string.Create(CultureInfo.InvariantCulture, $"{index}.csv"), Stream(rows))).ToList();
        var result = await this.Service().ImportTrezor(accountId, uploaded, CancellationToken.None);

        return (TrezorImportItem)result.Value;
    }

    private async Task ImportRevolut(Guid accountId, params string[] rows)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new RevolutImportService(
            context,
            new PostgresDistributedLock(context, TestUserContext.Default()),
            new CryptoTransferPairing(context),
            new ImportRunRecorder(context, TestUserContext.Default(), new PriceDownloadSignal(), TimeProvider.System),
            TimeProvider.System,
            NullLogger<RevolutImportService>.Instance);

        await service.ImportRevolut(accountId, new MemoryStream(Encoding.UTF8.GetBytes(RevolutStatement.Header + "\n" + string.Join('\n', rows) + "\n")), CancellationToken.None);
    }

    private async Task<Guid> CreateAccount(Platform platform, string name)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var account = new Account { Platform = platform, Name = name };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account.Id;
    }
}
