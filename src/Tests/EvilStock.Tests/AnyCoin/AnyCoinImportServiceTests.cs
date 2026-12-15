using System.Text;
using EvilBrains.EvilStock.Api.Contract.AnyCoin;
using EvilBrains.EvilStock.Api.Contract.Trezor;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Transfers;
using EvilBrains.EvilStock.Business.Trezor;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.AnyCoin;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trezor;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.ImportRuns;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.AnyCoin;

public class AnyCoinImportServiceTests
{
    private const string Bought = "1001,4. 1. 2026 10:00:00,BTC/CZK,BUY,0.0102,2000000,,,,,,";

    private const string Waiting = "1002,6. 1. 2026 10:00:00,ETH/CZK,BUY,0.5,60000,,,,,,";

    // 2026-01-05 12:00 UTC, 0.0002 BTC less than bought.
    private const string Arrived = "1767614400,,,RECV,aa01,,,own1,,0.01,BTC,,";

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("anycoin_import");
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
    public async Task APairedArrivalIsADepositOfThePaymentAndCostsIt()
    {
        var accountId = await this.CreateTrezorAccount();

        await this.ImportTrezor(accountId, Arrived);

        var item = await this.ImportAnyCoin(accountId, Bought, Waiting);
        var again = await this.ImportAnyCoin(accountId, Bought, Waiting);
        var history = await this.History();
        var last = history.Days[^1];
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var paired = await new TransferListService(context, new TestContextFactory(this.connectionString), TimeProvider.System).ListPairedTransfers(1, 20, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((item.NewPurchases, item.PairedPurchases), Is.EqualTo((2, 1)));
            Assert.That(item.WaitingPurchases, Is.EqualTo([new AnyCoinPurchaseItem { Day = new DateOnly(2026, 1, 6), Symbol = "ETH" }]));
            Assert.That((again.NewPurchases, again.KnownPurchases, again.PairedPurchases), Is.EqualTo((0, 2, 0)));
            Assert.That((last.Deposits, last.Invested), Is.EqualTo((20400m, 20400m)), "the payment is deposited and invested on the day of the arrival");
            Assert.That(history.Days[0].Day, Is.EqualTo(new DateOnly(2026, 1, 5)), "the waiting purchase is not booked");
            Assert.That(history.UnpairedTransfers, Is.Zero);
            Assert.That(paired.Items.Select(static transfer => (transfer.Symbol, transfer.Paid)), Is.EqualTo([("BTC", (decimal?)20400m)]), "the arrival is paired with the payment");
        }
    }

    [Test]
    public async Task APurchaseOneAccountBroughtIsKnownToAnother()
    {
        var first = await this.CreateTrezorAccount("Wallet");
        var second = await this.CreateTrezorAccount("Other");

        await this.ImportAnyCoin(first, Bought);

        var item = await this.ImportAnyCoin(second, Bought);

        Assert.That((item.NewPurchases, item.KnownPurchases, item.WaitingPurchases.Count), Is.EqualTo((0, 1, 0)));
    }

    [Test]
    public async Task APurchaseUploadedBeforeItsArrivalPairsWithTheTrezorUpload()
    {
        var accountId = await this.CreateTrezorAccount();

        var item = await this.ImportAnyCoin(accountId, Bought);
        var trezor = await this.ImportTrezor(accountId, Arrived);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.WaitingPurchases, Has.Count.EqualTo(1));
            Assert.That((trezor.PairedTransfers, trezor.UnpairedTransfers), Is.EqualTo((1, (IReadOnlyList<Api.Contract.Investments.UnpairedTransferItem>)[])));
        }
    }

    [Test]
    public async Task DeletingEitherUploadUndoesThePairAndUploadingItAgainRestoresIt()
    {
        var accountId = await this.CreateTrezorAccount();
        var trezor = await this.ImportTrezor(accountId, Arrived);
        var anyCoin = await this.ImportAnyCoin(accountId, Bought);

        await this.Delete(anyCoin.ImportRunId);

        var unpaired = await this.CountUnpairedArrivals();

        await this.ImportAnyCoin(accountId, Bought);
        await this.Delete(trezor.ImportRunId);

        var left = await this.CountTransactions();
        var restored = await this.ImportTrezor(accountId, Arrived);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(unpaired, Is.EqualTo(1), "the arrival waits for its other side again");
            Assert.That(left, Is.Zero, "the deposit and the payment went with the arrival");
            Assert.That(restored.PairedTransfers, Is.EqualTo(1));
        }
    }

    private async Task<Api.Contract.Investments.InvestmentHistoryItem> History()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new InvestmentHistoryService(context, new TestContextFactory(this.connectionString), TimeProvider.System, NullLogger<InvestmentHistoryService>.Instance);
        var result = await service.GetInvestmentHistory(portfolioIds: null, tagIds: null, untagged: false, from: null, to: null, CancellationToken.None);

        return (Api.Contract.Investments.InvestmentHistoryItem)result.Value;
    }

    private async Task<int> CountUnpairedArrivals()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await context.Transactions.CountAsync(static transaction => transaction.Kind == TransactionKind.TransferIn && transaction.TransferOutTransactionId == null);
    }

    private async Task<int> CountTransactions()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await context.Transactions.CountAsync();
    }

    private async Task Delete(Guid importRunId)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        await ImportRunServices.Create(context).DeleteImportRun(importRunId, CancellationToken.None);
    }

    private async Task<AnyCoinImportItem> ImportAnyCoin(Guid accountId, params string[] rows)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new AnyCoinImportService(
            context,
            new PostgresDistributedLock(context),
            new AnyCoinPurchasePairing(context),
            new ImportRunRecorder(context, new PriceDownloadSignal(), TimeProvider.System),
            TimeProvider.System,
            NullLogger<AnyCoinImportService>.Instance);
        var content = new MemoryStream(Encoding.UTF8.GetBytes($"{AnyCoinExport.Header}\n{string.Join('\n', rows)}\n"));

        var result = await service.ImportAnyCoin(accountId, content, CancellationToken.None);

        return (AnyCoinImportItem)result.Value;
    }

    private async Task<TrezorImportItem> ImportTrezor(Guid accountId, params string[] rows)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new TrezorImportService(
            context,
            new PostgresDistributedLock(context),
            new TrezorLedger(context),
            new CryptoTransferPairing(context),
            new AnyCoinPurchasePairing(context),
            new ImportRunRecorder(context, new PriceDownloadSignal(), TimeProvider.System),
            TimeProvider.System,
            NullLogger<TrezorImportService>.Instance);
        var content = new MemoryStream(Encoding.UTF8.GetBytes($"{TrezorExport.Header}\n{string.Join('\n', rows)}"));

        var result = await service.ImportTrezor(accountId, [new TrezorFile("btc.csv", content)], CancellationToken.None);

        return (TrezorImportItem)result.Value;
    }

    private async Task<Guid> CreateTrezorAccount(string name = "Wallet")
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var account = new Account { Platform = Platform.Trezor, Name = name };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account.Id;
    }
}
