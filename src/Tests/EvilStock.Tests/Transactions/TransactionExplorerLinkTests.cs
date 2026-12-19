using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Transactions;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Transactions;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trezor;
using EvilBrains.EvilStock.Tests.Data;

namespace EvilBrains.EvilStock.Tests.Transactions;

public class TransactionExplorerLinkTests
{
    private static readonly DateOnly Day = new(2026, 1, 5);

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("transaction_explorer_link");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        var wallet = new Portfolio { Account = new Account { Platform = Platform.Trezor, Name = "Wallet" }, Name = "Bitcoin" };
        var exchange = new Portfolio { Account = new Account { Platform = Platform.Revolut, Name = "Crypto" }, Name = "Bitcoin" };
        var bitcoin = new Asset { Kind = AssetKind.Crypto, Symbol = "BTC", Name = "Bitcoin", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Yahoo };
        var run = new ImportRun { Source = DataSource.Trezor, Account = wallet.Account, Started = DateTime.UtcNow, Finished = DateTime.UtcNow, Outcome = ImportOutcome.Succeeded };
        var content = JsonSerializer.Serialize(new Dictionary<string, string> { [TrezorExport.Columns[4]] = "ab12" });

        context.Assets.Add(bitcoin);
        context.Prices.Add(new Price { Asset = bitcoin, Day = Day, Close = 1000 });
        context.Transactions.AddRange(
            new Transaction
            {
                Portfolio = wallet,
                Day = Day,
                Kind = TransactionKind.TransferIn,
                RawRecord = new RawRecord { ImportRun = run, Line = 2, Content = content },
                Entries = [new Entry { Asset = bitcoin, Quantity = 0.5m }],
            },
            new Transaction
            {
                Portfolio = exchange,
                Day = Day,
                Kind = TransactionKind.TransferIn,
                Entries = [new Entry { Asset = bitcoin, Quantity = 0.2m }],
            });

        await context.SaveChangesAsync();
    }

    [Test]
    public async Task OnlyATransactionWithAKnownChainTransactionLinksToTheExplorer()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new TransactionListService(context, TimeProvider.System);

        var result = await service.GetTransactions(
            new TransactionListQuery(
                Selection: new SelectionQuery(PortfolioIds: null, TagIds: null, Untagged: false, AllTags: false),
                From: null,
                To: null,
                Groups: null,
                AssetKey: null,
                Search: null,
                GroupByDay: false,
                Page: 1,
                PageSize: 50),
            CancellationToken.None);

        Assert.That(
            ((TransactionListItem)result.Value).Items.Select(static item => (item.Quantity, item.ExplorerUrl)),
            Is.EquivalentTo([((decimal?)0.5m, "https://mempool.space/tx/ab12"), (0.2m, null)]));
    }
}
