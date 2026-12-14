using System.Text.Json;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Business.Wallets.BnbSmartChain;
using EvilBrains.EvilStock.Domain.Wallets.BnbSmartChain;
using EvilBrains.EvilStock.Tests.Trading212;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class BnbSmartChainReaderTests
{
    private const string Own = "0x1111111111111111111111111111111111111111";

    private const string Other = "0x2222222222222222222222222222222222222222";

    private const string Coai = "0x0A8D6C86e1bcE73fE4D0bD531e1a567306836EA5";

    private const string Key = "testkey123";

    // 2026-01-05 12:00 UTC.
    private const long Time = 1_767_614_400;

    private static readonly IOptions<WalletOptions> Options = Microsoft.Extensions.Options.Options.Create(new WalletOptions { NodeRealApiKey = Key });

    [Test]
    public async Task ADownloadRereadsTheDayBeforeTheBlockItLastReadInBothDirectionsAndBooksATransferListedTwiceOnce()
    {
        var client = new FakeNodeRealClient();

        client.Add(NodeRealDirection.From, [Sent('a', 1_000_100), Sent('b', 900_000)]);
        client.Add(NodeRealDirection.From, [Sent('b', 900_000), Sent('c', 850_000), Sent('d', 700_000)]);
        client.Add(NodeRealDirection.From, [Sent('e', 600_000)]);
        client.Add(NodeRealDirection.To, [Received('7', 1_000_300), Received('8', 500_000)]);

        var read = await new BnbSmartChainReader(client, Options).Read(Own, JsonSerializer.Serialize(new BlockCursor(1_000_000)), CancellationToken.None);
        var sent = read.Moves
            .Where(static move => move.Quantity < 0)
            .Select(static move => (move.TransactionId[2], move.Quantity));
        var transactions = read.Moves
            .Select(static move => move.TransactionId[2])
            .Distinct();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(transactions, Is.EquivalentTo(['a', 'b', 'c', '7']), "a transfer older than a day is not read");
            Assert.That(sent, Is.EquivalentTo([('a', -1m), ('b', -1m), ('c', -1m)]), "a transfer listed on two pages is booked once");
            Assert.That(client.Left(NodeRealDirection.From), Is.EqualTo(1), "the pages stop at the first block older than a day");
            Assert.That(BlockCursor.FromOrDefault(read.Cursor), Is.EqualTo(1_000_300), "the cursor is the newest block of both directions");
        }
    }

    [Test]
    public async Task AnAddressReadFirstIsReadWhole()
    {
        var client = new FakeNodeRealClient();

        client.Add(NodeRealDirection.From, [Sent('a', 1_000_100)]);
        client.Add(NodeRealDirection.From, [Sent('b', 5)]);

        var read = await new BnbSmartChainReader(client, Options).Read(Own, cursor: null, CancellationToken.None);
        var sent = read.Moves
            .Where(static move => move.Quantity < 0)
            .Select(static move => move.TransactionId[2]);

        Assert.That(sent, Is.EquivalentTo(['a', 'b']));
    }

    [Test]
    public void AListNamingTheSamePageAgainFailsTheRead()
    {
        var client = new FakeNodeRealClient { Repeat = true };

        client.Add(NodeRealDirection.From, [Sent('a', 1_000_100)]);

        Assert.That(async () => await new BnbSmartChainReader(client, Options).Read(Own, cursor: null, CancellationToken.None), Throws.TypeOf<FormatException>(), "a source that pages in a circle is broken");
    }

    [Test]
    public async Task ATokenOfAnotherContractDoesNotCountTowardTheLimitOfAList()
    {
        var client = new FakeNodeRealClient();
        var spam = Enumerable.Range(0, 10_001)
            .Select(static index => Received('b', 1_000_050) with { Category = NodeRealTransfers.Token, ContractAddress = Other, LogIndex = index })
            .ToArray();

        client.Add(NodeRealDirection.To, [Received('a', 1_000_100), .. spam]);

        var read = await new BnbSmartChainReader(client, Options).Read(Own, cursor: null, CancellationToken.None);

        Assert.That(read.Moves.Select(static move => move.TransactionId[2]), Is.EquivalentTo(['a']), "token spam fails no download");
    }

    [TestCaseSource(nameof(OfAnotherShape))]
    public void ATransferOfAnotherShapeFailsTheRead(NodeRealTransfer transfer)
    {
        var client = new FakeNodeRealClient();

        client.Add(NodeRealDirection.From, [transfer]);

        Assert.That(async () => await new BnbSmartChainReader(client, Options).Read(Own, cursor: null, CancellationToken.None), Throws.TypeOf<FormatException>());
    }

    [Test]
    public async Task TheBalancesAreOfBnbAndOfEachKnownToken()
    {
        var read = await new BnbSmartChainReader(new FakeNodeRealClient(), Options).Read(Own, cursor: null, CancellationToken.None);

        Assert.That(read.Balances.Select(static balance => (balance.Coin, balance.Quantity)), Is.EquivalentTo([("BNB", 1.5m), ("COAI", 2m)]));
    }

    [Test]
    public async Task TheKeyIsThePathOfARequestAndAnErrorOfTheNodeFailsTheCallWithoutIt()
    {
        using var handler = new FakeHandler();
        using var http = new HttpClient(handler) { BaseAddress = WalletHosts.NodeReal };

        handler.Responses.Enqueue(FakeHandler.Json($$$"""{"jsonrpc": "2.0", "id": 1, "error": {"code": -32000, "message": "invalid key {{{Key}}}"}}"""));

        var thrown = await Assert.ThrowsAsync<HttpRequestException>(async () => await new NodeRealClient(http, Options).ListTransfers(Own, NodeRealDirection.To, pageKey: null, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.Requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo($"https://bsc-mainnet.nodereal.io/v1/{Key}"));
            Assert.That(thrown!.Message, Does.Not.Contain(Key), "the error of the node is not passed on");
        }
    }

    private static IEnumerable<NodeRealTransfer> OfAnotherShape()
    {
        yield return Sent('a', 1_000_100) with { BlockNum = "0xfffffffffffffffff" };
        yield return Sent('a', 1_000_100) with { LogIndex = null };
        yield return Sent('a', 1_000_100) with { TraceIndex = null };
    }

    private static NodeRealTransfer Sent(char hash, long block)
    {
        return new NodeRealTransfer(NodeRealTransfers.External, $"0x{block:x}", Time, "0x" + new string(hash, 64), Own, "0xde0b6b3a7640000", 1, Other, GasPrice: 0, GasUsed: 21_000, LogIndex: 0, TraceIndex: 0);
    }

    private static NodeRealTransfer Received(char hash, long block)
    {
        return new NodeRealTransfer(NodeRealTransfers.External, $"0x{block:x}", Time, "0x" + new string(hash, 64), Other, "0xde0b6b3a7640000", 1, Own, GasPrice: 0, GasUsed: 21_000, LogIndex: 0, TraceIndex: 0);
    }

    private sealed class FakeNodeRealClient : INodeRealClient
    {
        private readonly Dictionary<NodeRealDirection, Queue<NodeRealTransfer[]>> pages = [];

        /// <summary>
        /// Every page names the same next page.
        /// </summary>
        public bool Repeat { get; init; }

        public void Add(NodeRealDirection direction, NodeRealTransfer[] transfers)
        {
            if (!this.pages.TryGetValue(direction, out var queue))
            {
                queue = [];
                this.pages[direction] = queue;
            }

            queue.Enqueue(transfers);
        }

        public int Left(NodeRealDirection direction)
        {
            return this.pages[direction].Count;
        }

        public Task<NodeRealPage> ListTransfers(string address, NodeRealDirection direction, string? pageKey, CancellationToken token)
        {
            if (!this.pages.TryGetValue(direction, out var queue) || queue.Count == 0)
                return Task.FromResult(new NodeRealPage([]));

            var transfers = this.Repeat ? queue.Peek() : queue.Dequeue();
            var next = this.Repeat || queue.Count > 0 ? "page" + queue.Count.ToString(CultureInfo.InvariantCulture) : "";

            return Task.FromResult(new NodeRealPage(transfers, next));
        }

        public Task<string> GetBalance(string address, CancellationToken token)
        {
            return Task.FromResult("0x14d1120d7b160000");
        }

        public Task<string> GetTokenBalance(string contract, string address, CancellationToken token)
        {
            return Task.FromResult(string.Equals(contract, Coai, StringComparison.OrdinalIgnoreCase) ? "0x0000000000000000000000000000000000000000000000001bc16d674ec80000" : "0x0");
        }
    }
}
