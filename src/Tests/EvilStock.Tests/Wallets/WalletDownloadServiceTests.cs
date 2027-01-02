using System.Net;
using System.Text;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Business.Trezor;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trezor;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.ImportRuns;
using EvilBrains.EvilStock.Tests.Prices;
using EvilBrains.EvilStock.Tests.SourceKeys;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class WalletDownloadServiceTests
{
    private static readonly DateOnly Day = new(2026, 1, 5);

    private static readonly string?[] NoCursors = [null, null];

    private static readonly string?[] BitcoinCursors = [null, "[\"BTC\", 1]"];

    private static readonly string?[] BitcoinCursorsAfterDelete = [null, null];

    private static readonly SourceKeyCipher Deployment = new(Options.Create(new SourceKeyOptions { EncryptionKey = EncryptionKeys.Of(1) }));

    private static readonly SourceKeyCipher OtherDeployment = new(Options.Create(new SourceKeyOptions { EncryptionKey = EncryptionKeys.Of(2) }));

    private readonly FixedClock clock = new(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("wallet_download");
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
        await context.WalletAddresses.ExecuteDeleteAsync();
        await context.Portfolios.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
        await context.Assets
            .Where(static asset => asset.Id != Asset.CzkId && asset.Id != Asset.EurId && asset.Id != Asset.UsdId)
            .ExecuteDeleteAsync();
    }

    [Test]
    public async Task ANetworkThatFailsIsAWarningAndIsReadFromTheSamePlaceNextTime()
    {
        var accountId = await this.CreateAccount();
        await this.AddAddress(accountId, WalletNetwork.Bitcoin, "btc-account");
        await this.AddAddress(accountId, WalletNetwork.Ethereum, "eth-address");

        var bitcoin = new FakeReader(WalletNetwork.Bitcoin, "BTC");
        var ethereum = new FakeReader(WalletNetwork.Ethereum, "ETH") { Failing = true };

        bitcoin.Moves.Add(new ChainMove("b1", Day, "BTC", TransactionKind.TransferIn, 0.5m, "own"));
        ethereum.Moves.Add(new ChainMove("e1", Day, "ETH", TransactionKind.TransferIn, 2m, "own"));

        await this.Download(bitcoin, ethereum);
        var failedRun = await this.LastRun();

        ethereum.Failing = false;
        this.clock.Now += TimeSpan.FromHours(2);
        await this.Download(bitcoin, ethereum);
        var nextRun = await this.LastRun();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((failedRun.Outcome, failedRun.NewRows), Is.EqualTo((ImportOutcome.SucceededWithWarnings, 1)), "the networks read are stored");
            Assert.That(failedRun.Warnings, Does.StartWith("Ethereum:"));
            Assert.That(ethereum.Cursors, Is.EqualTo(NoCursors).AsCollection, "a failed network keeps its cursor");
            Assert.That(bitcoin.Cursors, Is.EqualTo(BitcoinCursors).AsCollection);
            Assert.That((nextRun.Outcome, nextRun.NewRows), Is.EqualTo((ImportOutcome.Succeeded, 1)), "a transaction read again is not booked again");
            Assert.That(await this.Holdings(accountId), Is.EqualTo(["BTC:0.5", "ETH:2"]).AsCollection);
        }
    }

    [Test]
    public async Task ADownloadThatReadNoNetworkKeepsTheStatusASourceAnswered()
    {
        var accountId = await this.CreateAccount();
        await this.AddAddress(accountId, WalletNetwork.Ethereum, "eth-address");

        await this.Download(new FakeReader(WalletNetwork.Ethereum, "ETH") { Failing = true });
        var run = await this.LastRun();

        Assert.That((run.Outcome, run.HttpStatus), Is.EqualTo((ImportOutcome.Failed, 429)));
    }

    [Test]
    public async Task ATransactionOfTheExportIsBookedOnceAndABalanceOffTheChainIsAWarning()
    {
        var accountId = await this.CreateAccount();
        await this.AddAddress(accountId, WalletNetwork.Bitcoin, "btc-account");
        await this.Upload(accountId, "1767614400,,,RECV,aa01,,,own1,,0.5,BTC,,");

        var bitcoin = new FakeReader(WalletNetwork.Bitcoin, "BTC") { Balance = 0.6m };

        bitcoin.Moves.Add(new ChainMove("aa01", Day, "BTC", TransactionKind.TransferIn, 0.5m, "own1"));

        await this.Download(bitcoin);
        var run = await this.LastRun();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(run.NewRows, Is.Zero, "the export and the chain book a transaction once");
            Assert.That(run.Warnings, Is.EqualTo("BTC: v evidenci 0.5, na blockchainu 0.6"));
        }
    }

    [Test]
    public async Task ANetworkWhoseReaderLacksASettingIsAWarningAndIsNotRead()
    {
        var accountId = await this.CreateAccount();
        await this.AddAddress(accountId, WalletNetwork.Bitcoin, "btc-account");
        await this.AddAddress(accountId, WalletNetwork.BnbSmartChain, "bsc-address");

        var bitcoin = new FakeReader(WalletNetwork.Bitcoin, "BTC");
        var bnb = new FakeReader(WalletNetwork.BnbSmartChain, "BNB") { MissingSetting = "klíč NodeReal" };

        bitcoin.Moves.Add(new ChainMove("b1", Day, "BTC", TransactionKind.TransferIn, 0.5m, "own"));

        await this.Download(bitcoin, bnb);
        var run = await this.LastRun();

        using (Assert.EnterMultipleScope())
        {
            Assert.That((run.Outcome, run.NewRows), Is.EqualTo((ImportOutcome.SucceededWithWarnings, 1)), "the other networks are read");
            Assert.That(run.Warnings, Is.EqualTo("BNB Smart Chain: chybí klíč NodeReal, síť se nečte"));
            Assert.That(bnb.Cursors, Is.Empty, "a network without its setting is not read");
        }
    }

    [Test]
    public async Task AnEncryptedBitcoinKeyIsReadDecryptedAndNotReadWithAnotherDeploymentKey()
    {
        var accountId = await this.CreateAccount();
        await this.AddEncryptedKey(accountId, "zpub-account");
        await this.AddAddress(accountId, WalletNetwork.BnbSmartChain, "bsc-address");

        var bitcoin = new FakeReader(WalletNetwork.Bitcoin, "BTC");
        var bnb = new FakeReader(WalletNetwork.BnbSmartChain, "BNB");

        await this.Download(Deployment, bitcoin, bnb);
        this.clock.Now += TimeSpan.FromHours(2);
        await this.Download(OtherDeployment, bitcoin, bnb);
        var run = await this.LastRun();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bitcoin.Addresses, Is.EqualTo(["zpub-account"]).AsCollection, "the reader gets the key decrypted, and only with its deployment key");
            Assert.That(bnb.Addresses, Has.Count.EqualTo(2), "the other networks are read");
            Assert.That(run.Warnings, Is.EqualTo("Bitcoin: chybí šifrovací klíč nasazení, kterým byl klíč účtu uložen, síť se nečte"));
        }
    }

    [Test]
    public async Task DeletingAnUploadMakesTheNextDownloadReadTheAddressesWhole()
    {
        var accountId = await this.CreateAccount();
        await this.AddAddress(accountId, WalletNetwork.Bitcoin, "btc-account");
        await this.Upload(accountId, "1767614400,,,RECV,aa01,,,own1,,0.5,BTC,,");

        var bitcoin = new FakeReader(WalletNetwork.Bitcoin, "BTC");

        bitcoin.Moves.Add(new ChainMove("aa01", Day, "BTC", TransactionKind.TransferIn, 0.5m, "own1"));
        await this.Download(bitcoin);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var upload = await context.ImportRuns.SingleAsync(static run => run.Source == DataSource.Trezor);

            await ImportRunServices.Create(context).DeleteImportRun(upload.Id, CancellationToken.None);
        }

        this.clock.Now += TimeSpan.FromHours(2);
        await this.Download(bitcoin);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(bitcoin.Cursors, Is.EqualTo(BitcoinCursorsAfterDelete).AsCollection, "a deleted upload forgets the cursors of its account");
            Assert.That(await this.Holdings(accountId), Is.EqualTo(["BTC:0.5"]).AsCollection, "the download books again what the upload had");
        }
    }

    [Test]
    public async Task ADeletedDownloadComesBackWithTheNextOne()
    {
        var accountId = await this.CreateAccount();
        await this.AddAddress(accountId, WalletNetwork.Bitcoin, "btc-account");

        var bitcoin = new FakeReader(WalletNetwork.Bitcoin, "BTC");

        bitcoin.Moves.Add(new ChainMove("aa01", Day, "BTC", TransactionKind.TransferIn, 0.5m, "own1"));
        await this.Download(bitcoin);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var download = await context.ImportRuns.SingleAsync();
            var outcome = await ImportRunServices.Create(context).DeleteImportRun(download.Id, CancellationToken.None);

            Assert.That(outcome, Is.EqualTo(ImportRunDeleteOutcome.Deleted));
        }

        var deleted = await this.Holdings(accountId);

        this.clock.Now += TimeSpan.FromHours(2);
        await this.Download(bitcoin);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(deleted, Is.Empty, "the delete takes back the download's transactions");
            Assert.That(await this.Holdings(accountId), Is.EqualTo(["BTC:0.5"]).AsCollection, "the next download reads the addresses whole");
        }
    }

    [Test]
    public async Task ADownloadKeepsTheCursorsAnUploadDeleteResetMeanwhile()
    {
        var accountId = await this.CreateAccount();
        await this.AddAddress(accountId, WalletNetwork.Bitcoin, "btc-account");
        await this.Upload(accountId, "1767614400,,,RECV,aa01,,,own1,,0.5,BTC,,");

        var bitcoin = new FakeReader(WalletNetwork.Bitcoin, "BTC");

        bitcoin.Moves.Add(new ChainMove("aa01", Day, "BTC", TransactionKind.TransferIn, 0.5m, "own1"));
        await this.Download(bitcoin);

        bitcoin.WhileReading = async () =>
        {
            bitcoin.WhileReading = null;

            await using var context = TestDatabase.CreateContext(this.connectionString);
            var upload = await context.ImportRuns.SingleAsync(static run => run.Source == DataSource.Trezor);

            await ImportRunServices.Create(context).DeleteImportRun(upload.Id, CancellationToken.None);
        };
        this.clock.Now += TimeSpan.FromHours(2);
        await this.Download(bitcoin);
        this.clock.Now += TimeSpan.FromHours(2);
        await this.Download(bitcoin);

        Assert.That(bitcoin.Cursors[^1], Is.Null, "the download after the delete reads the address whole");
    }

    private async Task Download(params FakeReader[] readers)
    {
        await this.Download(Deployment, readers);
    }

    private async Task Download(SourceKeyCipher cipher, params FakeReader[] readers)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new WalletDownloadService(
            context,
            TestUserContext.Default(),
            new PostgresDistributedLock(context, TestUserContext.Default()),
            readers,
            new TrezorLedger(context),
            new CryptoTransferPairing(context),
            new AnyCoinPurchasePairing(context),
            new WalletDownloadSignal(),
            new ImportRunRecorder(context, TestUserContext.Default(), new PriceDownloadSignal(), this.clock),
            cipher,
            Options.Create(new WalletOptions()),
            this.clock,
            NullLogger<WalletDownloadService>.Instance);

        await service.DownloadWallets(WalletDownloadTrigger.Scheduled, CancellationToken.None);
    }

    private async Task Upload(Guid accountId, string row)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new TrezorImportService(
            context,
            new PostgresDistributedLock(context, TestUserContext.Default()),
            new TrezorLedger(context),
            new CryptoTransferPairing(context),
            new AnyCoinPurchasePairing(context),
            new ImportRunRecorder(context, TestUserContext.Default(), new PriceDownloadSignal(), this.clock),
            this.clock,
            NullLogger<TrezorImportService>.Instance);
        var file = new MemoryStream(Encoding.UTF8.GetBytes(TrezorExport.Header + "\n" + row));

        await service.ImportTrezor(accountId, [new TrezorFile("btc.csv", file)], CancellationToken.None);
    }

    private async Task<ImportRun> LastRun()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await context.ImportRuns
            .Where(static run => run.Source == DataSource.Blockchain)
            .OrderByDescending(static run => run.Started)
            .FirstAsync();
    }

    private async Task<List<string>> Holdings(Guid accountId)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var entries = await context.Entries
            .Where(entry => entry.Transaction!.Portfolio!.AccountId == accountId)
            .Select(static entry => new { entry.Asset!.Symbol, entry.Quantity })
            .ToListAsync();

        return entries
            .GroupBy(static entry => entry.Symbol, StringComparer.Ordinal)
            .OrderBy(static coin => coin.Key, StringComparer.Ordinal)
            .Select(static coin => string.Create(CultureInfo.InvariantCulture, $"{coin.Key}:{coin.Sum(static entry => entry.Quantity):0.##}"))
            .ToList();
    }

    private async Task<Guid> CreateAccount()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var account = new Account { Platform = Platform.Trezor, Name = "Trezor" };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account.Id;
    }

    private async Task AddAddress(Guid accountId, WalletNetwork network, string address)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        context.WalletAddresses.Add(new WalletAddress { AccountId = accountId, Network = network, Address = address });
        await context.SaveChangesAsync();
    }

    private async Task AddEncryptedKey(Guid accountId, string key)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var id = Guid.CreateVersion7();

        context.WalletAddresses.Add(new WalletAddress
        {
            Id = id,
            AccountId = accountId,
            Network = WalletNetwork.Bitcoin,
            Address = Deployment.Fingerprint(key),
            EncryptedKey = Deployment.EncryptText(key, BitcoinKeys.Associated(id)),
        });
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Answers its moves and balance, records the cursor of each read, runs <c>WhileReading</c> inside a read, fails while
    /// asked to and lacks the setting it is given.
    /// </summary>
    private sealed class FakeReader(WalletNetwork network, string coin) : IWalletReader
    {
        public List<ChainMove> Moves { get; } = [];

        public List<string?> Cursors { get; } = [];

        public List<string> Addresses { get; } = [];

        public bool Failing { get; set; }

        public Func<Task>? WhileReading { get; set; }

        public decimal? Balance { get; init; }

        public string? MissingSetting { get; init; }

        public Task<string?> FindMissingSetting(CancellationToken token)
        {
            return Task.FromResult(this.MissingSetting);
        }

        public WalletNetwork Network => network;

        public async Task<WalletRead> Read(string address, string? cursor, CancellationToken token)
        {
            this.Cursors.Add(cursor);
            this.Addresses.Add(address);

            if (this.WhileReading is not null)
                await this.WhileReading();

            if (this.Failing)
                throw new HttpRequestException("The source is down.", inner: null, HttpStatusCode.TooManyRequests);

            var balance = this.Balance ?? this.Moves.Sum(static move => move.Quantity);

            return new WalletRead([.. this.Moves], [new CoinBalance(coin, balance)], string.Create(CultureInfo.InvariantCulture, $"[\"{coin}\", {this.Moves.Count}]"));
        }
    }
}
