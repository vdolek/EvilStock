using System.Text.Json;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Business.Wallets.Ethereum;
using EvilBrains.EvilStock.Domain.Wallets.Ethereum;
using EvilBrains.EvilStock.Tests.Trading212;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class EthereumReaderTests
{
    private const string Own = "0x1111111111111111111111111111111111111111";

    private const string Other = "0x2222222222222222222222222222222222222222";

    private const string Wepe = "0xccb365d2e11ae4d6d74715c680f56cf58bf4bf10";

    private const string Scam = "0x3333333333333333333333333333333333333333";

    private static readonly DateTimeOffset Time = new(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task ADownloadRereadsTheDayBeforeTheBlockItLastReadAndWaitsForAPendingTransaction()
    {
        var client = new FakeBlockscoutClient();

        client.Add(BlockscoutList.Transactions, [Receipt('a', block: null), Receipt('b', 10_100)]);
        client.Add(BlockscoutList.Transactions, [Receipt('c', 3_000), Receipt('d', 2_000)]);
        client.Add(BlockscoutList.Transactions, [Receipt('e', 1_000)]);
        client.Add(BlockscoutList.InternalTransactions, [Call('7', 10_300), Call('8', 9_500)]);

        var read = await new EthereumReader(client).Read(Own, JsonSerializer.Serialize(new BlockCursor(10_000)), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(read.Moves.Select(static move => move.TransactionId[2]), Is.EquivalentTo(['b', 'c', '7', '8']), "a call listed late in a block already read is read, a pending transaction and one older than a day are not");
            Assert.That(client.Left(BlockscoutList.Transactions), Is.EqualTo(1), "the pages stop at the first block older than a day");
            Assert.That(BlockCursor.FromOrDefault(read.Cursor), Is.EqualTo(10_300), "the cursor is the newest block of every list");
        }
    }

    [Test]
    public void AListNamingTheSamePageAgainFailsTheRead()
    {
        var client = new FakeBlockscoutClient { Repeat = true };

        client.Add(BlockscoutList.Transactions, [Receipt('a', 10_100)]);

        Assert.That(async () => await new EthereumReader(client).Read(Own, cursor: null, CancellationToken.None), Throws.TypeOf<FormatException>(), "a source that pages in a circle is broken");
    }

    [Test]
    public async Task TheBalanceOfATokenCountsOnlyByItsContract()
    {
        var client = new FakeBlockscoutClient();

        client.Balances.Add(new BlockscoutTokenBalance(new BlockscoutToken(Wepe), "2000000000000000000"));
        client.Balances.Add(new BlockscoutTokenBalance(new BlockscoutToken(Scam), "9000000000000000000"));

        var read = await new EthereumReader(client).Read(Own, cursor: null, CancellationToken.None);

        Assert.That(read.Balances.Select(static balance => (balance.Coin, balance.Quantity)), Is.EquivalentTo([("ETH", 1.5m), ("WEPE", 2m)]));
    }

    [Test]
    public void AParameterOfTheNextPageThatIsNotAScalarIsRejected()
    {
        using var handler = new FakeHandler();
        using var http = new HttpClient(handler) { BaseAddress = WalletHosts.Blockscout };
        var next = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"block_number": {"a": 1}}""");

        Assert.That(async () => await new BlockscoutClient(http).GetPage<BlockscoutTransaction>(Own, BlockscoutList.Transactions, next, CancellationToken.None), Throws.TypeOf<FormatException>());
        Assert.That(handler.Requests, Is.Empty, "a hostile page never shapes a request");
    }

    [Test]
    public async Task TheNextPageIsAskedForOnTheFixedPathWithItsParametersEscaped()
    {
        using var handler = new FakeHandler();
        using var http = new HttpClient(handler) { BaseAddress = WalletHosts.Blockscout };
        var next = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>("""{"block_number": 120, "hash": "a&b=c/../d"}""")!;

        handler.Responses.Enqueue(FakeHandler.Json("""{"items": []}"""));
        await new BlockscoutClient(http).GetPage<BlockscoutTokenTransfer>(Own, BlockscoutList.TokenTransfers, next, CancellationToken.None);

        Assert.That(handler.Requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo($"https://eth.blockscout.com/api/v2/addresses/{Own}/token-transfers?type=ERC-20&block_number=120&hash=a%26b%3Dc%2F..%2Fd"));
    }

    private static BlockscoutTransaction Receipt(char hash, long? block)
    {
        return new BlockscoutTransaction("0x" + new string(hash, 64), "1000000000000000000", new BlockscoutAccount(Other), block, Time, "ok", To: new BlockscoutAccount(Own));
    }

    private static BlockscoutInternalTransaction Call(char hash, long block)
    {
        return new BlockscoutInternalTransaction("0x" + new string(hash, 64), block, Time, Success: true, "1000000000000000000", Index: 1, new BlockscoutAccount(Own), new BlockscoutAccount(Other));
    }

    private sealed class FakeBlockscoutClient : IBlockscoutClient
    {
        private readonly Dictionary<BlockscoutList, Queue<object[]>> pages = [];

        /// <summary>
        /// Every page names the same next page.
        /// </summary>
        public bool Repeat { get; init; }

        public List<BlockscoutTokenBalance> Balances { get; } = [];

        public void Add(BlockscoutList list, object[] items)
        {
            if (!this.pages.TryGetValue(list, out var queue))
            {
                queue = [];
                this.pages[list] = queue;
            }

            queue.Enqueue(items);
        }

        public int Left(BlockscoutList list)
        {
            return this.pages[list].Count;
        }

        public Task<BlockscoutAddress> GetAddress(string address, CancellationToken token)
        {
            return Task.FromResult(new BlockscoutAddress(address, "1500000000000000000"));
        }

        public Task<BlockscoutPage<T>> GetPage<T>(string address, BlockscoutList list, IReadOnlyDictionary<string, JsonElement>? next, CancellationToken token)
        {
            if (!this.pages.TryGetValue(list, out var queue) || queue.Count == 0)
                return Task.FromResult(new BlockscoutPage<T>([]));

            var items = (this.Repeat ? queue.Peek() : queue.Dequeue()).Cast<T>().ToList();
            var more = this.Repeat || queue.Count > 0 ? new Dictionary<string, JsonElement>(StringComparer.Ordinal) { ["page"] = JsonSerializer.SerializeToElement(queue.Count) } : null;

            return Task.FromResult(new BlockscoutPage<T>(items, more));
        }

        public Task<List<BlockscoutTokenBalance>> ListTokenBalances(string address, CancellationToken token)
        {
            return Task.FromResult(this.Balances);
        }
    }
}
