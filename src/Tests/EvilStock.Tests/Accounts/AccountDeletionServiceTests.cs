using System.Text;
using EvilBrains.EvilStock.Api.Contract.Accounts;
using EvilBrains.EvilStock.Api.Contract.Portu;
using EvilBrains.EvilStock.Business.Accounts;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Accounts;

public class AccountDeletionServiceTests
{
    private const string Deposit = "05.01.2026;Main;Vklad z bankovního účtu;;;;;;1 000,00;CZK;;";

    private const string TransferOut = "06.01.2026;Main;Převod do Main (DIP);;;;;;-40,00;CZK;;";

    private const string TransferIn = "06.01.2026;Main (DIP);Převod z Main;;;;;;40,00;CZK;;";

    private readonly List<ApplicationDbContext> contexts = [];

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("account_deletion");
    }

    [SetUp]
    public async Task ClearAccounts()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Transactions.ExecuteDeleteAsync();
        await context.ImportRuns.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
        await context.Tags.ExecuteDeleteAsync();
    }

    [TearDown]
    public async Task DisposeContexts()
    {
        foreach (var context in this.contexts)
            await context.DisposeAsync();

        this.contexts.Clear();
    }

    [Test]
    public async Task DeletingAnAccountTakesEverythingOfItAndLeavesTheOtherAccounts()
    {
        var classicId = await this.CreateAccount("Classic");
        var pensionId = await this.CreateAccount("Pension");

        await this.Import(classicId, Deposit, TransferOut);
        await this.Import(classicId, "07.01.2026;Main;Vklad z bankovního účtu;;;;;;500,00;CZK;;");
        await this.Import(pensionId, TransferIn);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var portfolios = await context.Portfolios.ToListAsync();

            context.Tags.Add(new Tag { Name = "All", Portfolios = portfolios.ConvertAll(static portfolio => new PortfolioTag { PortfolioId = portfolio.Id }) });
            context.WalletAddresses.Add(new WalletAddress { AccountId = classicId, Network = WalletNetwork.Ethereum, Address = "0x0000000000000000000000000000000000000001" });
            await context.SaveChangesAsync();
        }

        var preview = await this.Service().PreviewAccountDelete(classicId, CancellationToken.None);
        var failure = await this.Service().DeleteAccount(classicId, CancellationToken.None);

        await using var check = TestDatabase.CreateContext(this.connectionString);
        var transferIn = await check.Transactions.SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(preview.Value, Is.EqualTo(new AccountDeletionItem { Portfolios = 1, Transactions = 3, ImportRuns = 2, WalletAddresses = 1, UnpairedTransfers = 1, Purchases = 0 }));
            Assert.That(failure, Is.Null);
            Assert.That(await check.Accounts.Select(static account => account.Name).ToListAsync(), Is.EqualTo(["Pension"]));
            Assert.That(await check.ImportRuns.CountAsync(), Is.EqualTo(1), "the runs of the account go with it");
            Assert.That(await check.RawRecords.CountAsync(), Is.EqualTo(1), "the rows of its runs go with them");
            Assert.That(await check.WalletAddresses.AnyAsync(), Is.False);
            Assert.That(transferIn.TransferOutTransactionId, Is.Null, "the other side waits for its pair again");
            Assert.That(await check.Tags.Select(static tag => tag.Portfolios.Count).SingleAsync(), Is.EqualTo(1), "the tag stays with the other portfolios");
        }
    }

    [TestCase(Platform.Trading212, "Trading212Download")]
    [TestCase(Platform.Trezor, "WalletDownload")]
    public async Task ADeleteDuringADownloadOfItsSourceAnswersAtOnceAndKeepsTheAccount(Platform platform, string downloadLock)
    {
        Guid accountId;

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var account = new Account { Platform = platform, Name = "Downloading" };

            context.Accounts.Add(account);
            await context.SaveChangesAsync();
            accountId = account.Id;
        }

        await using var download = TestDatabase.CreateContext(this.connectionString);
        await using var held = await new PostgresDistributedLock(download, TestUserContext.Default()).TryAcquire(Enum.Parse<LockName>(downloadLock), CancellationToken.None);

        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var failure = await this.Service().DeleteAccount(accountId, limit.Token);

        await using var check = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failure, Is.EqualTo(AccountFailure.DownloadRunning));
            Assert.That(await check.Accounts.AnyAsync(account => account.Id == accountId, limit.Token), Is.True);
        }
    }

    [Test]
    public async Task AMissingAccountIsReported()
    {
        var preview = await this.Service().PreviewAccountDelete(Guid.NewGuid(), CancellationToken.None);
        var failure = await this.Service().DeleteAccount(Guid.NewGuid(), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(preview.Value, Is.EqualTo(AccountFailure.NotFound));
            Assert.That(failure, Is.EqualTo(AccountFailure.NotFound));
        }
    }

    private static MemoryStream Stream(params string[] rows)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes("\uFEFF" + PortuCsv.Header + "\r\n" + string.Join("\r\n", rows) + "\r\n"));
    }

    private AccountDeletionService Service()
    {
        var context = this.CreateContext();

        return new AccountDeletionService(
            context,
            new PostgresDistributedLock(context, TestUserContext.Default()),
            new PortuTransferPairing(context),
            new CryptoTransferPairing(context),
            new AnyCoinPurchasePairing(context));
    }

    private async Task Import(Guid accountId, params string[] rows)
    {
        var context = this.CreateContext();
        var service = new PortuImportService(
            context,
            new PostgresDistributedLock(context, TestUserContext.Default()),
            new PortuTransferPairing(context),
            new ImportRunRecorder(context, TestUserContext.Default(), new PriceDownloadSignal(), TimeProvider.System),
            TimeProvider.System,
            NullLogger<PortuImportService>.Instance);

        var result = await service.ImportPortu(accountId, Stream(rows), acceptMissing: false, CancellationToken.None);

        Assert.That(result.Value, Is.TypeOf<PortuImportItem>());
    }

    private ApplicationDbContext CreateContext()
    {
        var context = TestDatabase.CreateContext(this.connectionString);

        this.contexts.Add(context);

        return context;
    }

    private async Task<Guid> CreateAccount(string name)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var account = new Account { Platform = Platform.Portu, Name = name };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account.Id;
    }
}
