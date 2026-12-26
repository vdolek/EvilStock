using System.Text;
using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Revolut;
using EvilBrains.EvilStock.Business.Transfers;
using EvilBrains.EvilStock.Business.Trezor;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Revolut;
using EvilBrains.EvilStock.Domain.Trezor;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.ImportRuns;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Transfers;

public class TransferDecisionServiceTests
{
    // 2026-01-05, 2026-01-06 and 2026-01-08 at 12:00 UTC.
    private const string SentXrp = "1767614400,,,SENT,xr01,,,other,,100,XRP,,";

    private const string ReceivedBnb = "1767700800,,,RECV,bn01,,,own1,,0.2,BNB,,";

    private const string ReceivedBnbLater = "1767873600,,,RECV,bn02,,,own1,,0.3,BNB,,";

    private const string ReceivedBtc = "1767614400,,,RECV,bt01,,,own2,,0.001,BTC,,";

    private static readonly DateOnly FirstDay = new(2026, 1, 4);

    private static readonly DateOnly LastDay = new(2026, 1, 9);

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("transfer_decision");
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
        await context.Prices.ExecuteDeleteAsync();
        await context.Assets
            .Where(static asset => asset.Id != Asset.CzkId && asset.Id != Asset.EurId && asset.Id != Asset.UsdId)
            .ExecuteDeleteAsync();
    }

    [Test]
    public async Task AnExchangePairsACoinWithAnotherOfTheSameOrNextDayAndEitherSideTakesItBack()
    {
        var accountId = await this.CreateAccount(Platform.Trezor, "Wallet");
        await this.ImportTrezor(accountId, [SentXrp], [ReceivedBnb, ReceivedBnbLater]);
        await this.AddPrices();

        var before = await this.Transfers();
        var sent = before.UnpairedTransfers.Single(static transfer => string.Equals(transfer.Symbol, "XRP", StringComparison.Ordinal));
        var received = before.UnpairedTransfers.Single(static transfer => string.Equals(transfer.Symbol, "BNB", StringComparison.Ordinal) && transfer.Day == new DateOnly(2026, 1, 6));
        var later = before.UnpairedTransfers.Single(static transfer => string.Equals(transfer.Symbol, "BNB", StringComparison.Ordinal) && transfer.Day == new DateOnly(2026, 1, 8));

        var tooLate = await this.Decide(async service => await service.ExchangeTransfer(sent.TransactionId, later.TransactionId, CancellationToken.None));
        var reversed = await this.Decide(async service => await service.ExchangeTransfer(received.TransactionId, sent.TransactionId, CancellationToken.None));
        var exchanged = await this.Decide(async service => await service.ExchangeTransfer(sent.TransactionId, received.TransactionId, CancellationToken.None));
        var after = await this.Transfers();
        var pairedAgain = await this.Decide(async service => await service.ExchangeTransfer(later.TransactionId, received.TransactionId, CancellationToken.None));
        var takenBack = await this.Decide(async service => await service.TakeBackTransfer(received.TransactionId, CancellationToken.None));
        var undone = await this.Transfers();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sent.ExchangeCandidates.Select(static candidate => candidate.TransactionId), Is.EqualTo([received.TransactionId]), "an arrival two days later is no candidate");
            Assert.That(tooLate, Is.EqualTo(TransferDecisionOutcome.NotExchangeable));
            Assert.That(reversed, Is.EqualTo(TransferDecisionOutcome.NotExchangeable), "an exchange gives by a transfer out");
            Assert.That(exchanged, Is.EqualTo(TransferDecisionOutcome.Done));
            Assert.That(after.UnpairedTransfers.Select(static transfer => transfer.TransactionId), Is.EqualTo([later.TransactionId]));
            Assert.That(after.ConfirmedTransfers.Select(static transfer => (transfer.TransactionId, transfer.ExchangedFor)), Is.EqualTo([(sent.TransactionId, "BNB")]), "an exchange shows once");
            Assert.That(after.ConfirmedTransfers.Select(static transfer => transfer.Value), Is.EqualTo([(decimal?)null]), "an exchange has no value of the day");
            Assert.That(pairedAgain, Is.EqualTo(TransferDecisionOutcome.NotOpen), "a paired side is not open");
            Assert.That(takenBack, Is.EqualTo(TransferDecisionOutcome.Done));
            Assert.That(undone.UnpairedTransfers, Has.Count.EqualTo(3));
            Assert.That(undone.ConfirmedTransfers, Is.Empty);
        }
    }

    [Test]
    public async Task AConfirmedTransferLeavesTheWarningUntilTakenBack()
    {
        var accountId = await this.CreateAccount(Platform.Trezor, "Wallet");
        await this.ImportTrezor(accountId, [ReceivedBnb]);
        await this.AddPrices();
        var transfer = (await this.Transfers()).UnpairedTransfers.Single();

        var confirmed = await this.Decide(async service => await service.ConfirmTransfer(transfer.TransactionId, CancellationToken.None));
        var again = await this.Decide(async service => await service.ConfirmTransfer(transfer.TransactionId, CancellationToken.None));
        var after = await this.Transfers();
        var afterHistory = await this.History();
        var takenBack = await this.Decide(async service => await service.TakeBackTransfer(transfer.TransactionId, CancellationToken.None));
        var takenBackAgain = await this.Decide(async service => await service.TakeBackTransfer(transfer.TransactionId, CancellationToken.None));
        var unknown = await this.Decide(static async service => await service.ConfirmTransfer(Guid.NewGuid(), CancellationToken.None));
        var undone = await this.Transfers();
        var undoneHistory = await this.History();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(confirmed, Is.EqualTo(TransferDecisionOutcome.Done));
            Assert.That(again, Is.EqualTo(TransferDecisionOutcome.NotOpen));
            Assert.That(after.UnpairedTransfers, Is.Empty);
            Assert.That(after.ConfirmedTransfers.Select(static item => (item.TransactionId, item.ExchangedFor)), Is.EqualTo([(transfer.TransactionId, (string?)null)]));
            Assert.That(afterHistory.Period.Deposits, Is.EqualTo(undoneHistory.Period.Deposits), "a confirmed transfer in counts as a deposit as before");
            Assert.That(takenBack, Is.EqualTo(TransferDecisionOutcome.Done));
            Assert.That(takenBackAgain, Is.EqualTo(TransferDecisionOutcome.NotConfirmed));
            Assert.That(unknown, Is.EqualTo(TransferDecisionOutcome.NotFound));
            Assert.That(undone.UnpairedTransfers, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task AConfirmedSendIsNotPairedUntilTakenBack()
    {
        var revolutId = await this.CreateAccount(Platform.Revolut, "Revolut");
        var walletId = await this.CreateAccount(Platform.Trezor, "Wallet");
        await this.ImportRevolut(revolutId, "BTC,Buy,0.002,\"2,000,000.00 CZK\",\"4,000.00 CZK\",0.00 CZK,\"Jan 4, 2026, 1:00:00 PM\"", "BTC,Send,0.001,\"2,000,000.00 CZK\",\"2,000.00 CZK\",0.00 CZK,\"Jan 5, 2026, 1:00:00 PM\"");
        await this.AddPrices();
        var send = (await this.Transfers()).UnpairedTransfers.Single();
        await this.Decide(async service => await service.ConfirmTransfer(send.TransactionId, CancellationToken.None));

        await this.ImportTrezor(walletId, [ReceivedBtc]);
        var confirmed = await this.Transfers();
        await this.Decide(async service => await service.TakeBackTransfer(send.TransactionId, CancellationToken.None));
        var takenBack = await this.Transfers();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(confirmed.UnpairedTransfers.Select(static transfer => transfer.Kind), Is.EqualTo([TransactionKind.TransferIn]), "the user's decision holds against pairing");
            Assert.That(takenBack.UnpairedTransfers, Is.Empty, "taking back pairs the send with its arrival");
            Assert.That(takenBack.ConfirmedTransfers, Is.Empty);
            Assert.That(
                takenBack.PairedTransfers.Select(static transfer => (transfer.From.Account, transfer.To.Account, transfer.Symbol, transfer.Quantity, transfer.Paid)),
                Is.EqualTo([("Revolut", "Wallet", "BTC", 0.001m, (decimal?)null)]));
        }
    }

    [Test]
    public async Task ATransferStatesItsQuantityValueOfTheDayAndBlockchainTransaction()
    {
        var revolutId = await this.CreateAccount(Platform.Revolut, "Revolut");
        var walletId = await this.CreateAccount(Platform.Trezor, "Wallet");
        await this.ImportRevolut(revolutId, "BTC,Buy,0.002,\"2,000,000.00 CZK\",\"4,000.00 CZK\",0.00 CZK,\"Jan 4, 2026, 1:00:00 PM\"", "BTC,Send,0.001,\"2,000,000.00 CZK\",\"2,000.00 CZK\",0.00 CZK,\"Jan 5, 2026, 1:00:00 PM\"");
        await this.ImportTrezor(walletId, [ReceivedBnb]);
        await this.AddPrices();
        var before = await this.Transfers();
        var received = before.UnpairedTransfers.Single(static transfer => string.Equals(transfer.Symbol, "BNB", StringComparison.Ordinal));
        await this.Decide(async service => await service.ConfirmTransfer(received.TransactionId, CancellationToken.None));
        var after = await this.Transfers();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                before.UnpairedTransfers.Select(static transfer => (transfer.Symbol, transfer.Quantity, transfer.Value, transfer.ExplorerUrl)),
                Is.EqualTo([("BNB", 0.2m, (decimal?)200_000m, (string?)"https://bscscan.com/tx/bn01"), ("BTC", 0.001m, 1_000m, null)]),
                "only a Trezor transfer knows its blockchain transaction");
            Assert.That(
                after.ConfirmedTransfers.Select(static transfer => (transfer.Quantity, transfer.Value, transfer.ExplorerUrl)),
                Is.EqualTo([(0.2m, (decimal?)200_000m, (string?)"https://bscscan.com/tx/bn01")]));
        }
    }

    [Test]
    public async Task ATransferOfAnAssetWithoutASourcePriceIsValuedByTheTradesOfTheDay()
    {
        var accountId = await this.CreateAccount(Platform.Trading212, "Broker");
        var day = new DateOnly(2026, 1, 5);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var portfolio = new Portfolio { AccountId = accountId, Name = "Stocks" };
            var stock = new Asset { Kind = AssetKind.Stock, Symbol = "SYN", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.None };

            context.Portfolios.Add(portfolio);
            context.Assets.Add(stock);
            context.Transactions.AddRange(
                new Transaction
                {
                    Portfolio = portfolio,
                    Day = day,
                    Kind = TransactionKind.Buy,
                    Entries = [new Entry { Asset = stock, Quantity = 4 }, new Entry { AssetId = Asset.UsdId, Quantity = -20 }],
                },
                new Transaction { Portfolio = portfolio, Day = day, Kind = TransactionKind.TransferOut, Entries = [new Entry { Asset = stock, Quantity = -3 }] });

            await context.SaveChangesAsync();
        }

        await this.AddPrices();

        var transfers = await this.Transfers();

        Assert.That(
            transfers.UnpairedTransfers.Select(static transfer => (transfer.Symbol, transfer.Quantity, transfer.Value)),
            Is.EqualTo([("SYN", 3m, (decimal?)15_000m)]),
            "three pieces at five dollars of a thousand korunas");
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task DeletingTheRunOfOneSideUndoesTheExchange(bool receivedLast)
    {
        var accountId = await this.CreateAccount(Platform.Trezor, "Wallet");
        var firstRunId = await this.ImportTrezor(accountId, receivedLast ? [SentXrp] : [ReceivedBnb]);
        var lastRunId = await this.ImportTrezor(accountId, receivedLast ? [ReceivedBnb] : [SentXrp]);
        await this.AddPrices();
        var before = await this.Transfers();
        var sent = before.UnpairedTransfers.Single(static transfer => string.Equals(transfer.Symbol, "XRP", StringComparison.Ordinal));
        var received = before.UnpairedTransfers.Single(static transfer => string.Equals(transfer.Symbol, "BNB", StringComparison.Ordinal));
        await this.Decide(async service => await service.ExchangeTransfer(sent.TransactionId, received.TransactionId, CancellationToken.None));

        await using (var context = TestDatabase.CreateContext(this.connectionString))
            await ImportRunServices.Create(context).DeleteImportRun(lastRunId, CancellationToken.None);

        var after = await this.Transfers();
        var left = receivedLast ? sent : received;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(firstRunId, Is.Not.EqualTo(lastRunId));
            Assert.That(after.UnpairedTransfers.Select(static transfer => transfer.TransactionId), Is.EqualTo([left.TransactionId]), "the side left is open again");
            Assert.That(after.ConfirmedTransfers, Is.Empty);
        }
    }

    private static MemoryStream Stream(string[] rows)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes(TrezorExport.Header + "\n" + string.Join('\n', rows)));
    }

    private async Task<TransferDecisionOutcome> Decide(Func<TransferDecisionService, Task<TransferDecisionOutcome>> decide)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new TransferDecisionService(
            context,
            new PostgresDistributedLock(context, TestUserContext.Default()),
            new PortuTransferPairing(context),
            new CryptoTransferPairing(context),
            new AnyCoinPurchasePairing(context));

        return await decide(service);
    }

    private async Task<InvestmentHistoryItem> History()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var result = await new InvestmentHistoryService(context, TimeProvider.System).GetInvestmentHistory(new SelectionQuery(PortfolioIds: null, TagIds: null, Untagged: false, AllTags: false), from: null, LastDay, CancellationToken.None);

        return (InvestmentHistoryItem)result.Value;
    }

    private async Task<TransferLists> Transfers()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new TransferListService(context, TimeProvider.System);

        return new TransferLists(
            (await service.ListUnpairedTransfers(1, 100, CancellationToken.None)).Items,
            (await service.ListConfirmedTransfers(1, 100, CancellationToken.None)).Items,
            (await service.ListPairedTransfers(1, 100, CancellationToken.None)).Items);
    }

    private async Task<Guid> ImportTrezor(Guid accountId, params string[][] files)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new TrezorImportService(
            context,
            new PostgresDistributedLock(context, TestUserContext.Default()),
            new TrezorLedger(context),
            new CryptoTransferPairing(context),
            new AnyCoinPurchasePairing(context),
            new ImportRunRecorder(context, TestUserContext.Default(), new PriceDownloadSignal(), TimeProvider.System),
            TimeProvider.System,
            NullLogger<TrezorImportService>.Instance);
        var uploaded = files.Select(static (rows, index) => new TrezorFile(string.Create(CultureInfo.InvariantCulture, $"{index}.csv"), Stream(rows))).ToList();

        var result = await service.ImportTrezor(accountId, uploaded, CancellationToken.None);

        return ((Api.Contract.Trezor.TrezorImportItem)result.Value).ImportRunId;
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

    /// <summary>
    /// Every coin and the dollar have a price each day, so no transfer in is dust.
    /// </summary>
    private async Task AddPrices()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var assetIds = await context.Assets
            .Where(static asset => asset.Kind == AssetKind.Crypto || asset.Id == Asset.UsdId)
            .Select(static asset => asset.Id)
            .ToListAsync();

        for (var day = FirstDay; day <= LastDay; day = day.AddDays(1))
            context.Prices.AddRange(assetIds.Select(assetId => new Price { AssetId = assetId, Day = day, Close = 1000 }));

        await context.SaveChangesAsync();
    }

    private async Task<Guid> CreateAccount(Platform platform, string name)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var account = new Account { Platform = platform, Name = name };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account.Id;
    }

    private sealed record TransferLists(
        IReadOnlyList<OpenTransferItem> UnpairedTransfers,
        IReadOnlyList<ConfirmedTransferItem> ConfirmedTransfers,
        IReadOnlyList<Api.Contract.Transfers.PairedTransferItem> PairedTransfers);
}
