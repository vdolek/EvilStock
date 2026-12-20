using System.Text.Json;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Business.Wallets.NodeReal;
using EvilBrains.EvilStock.Domain.SourceKeys;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.NodeReal;
using EvilBrains.EvilStock.Tests.SourceKeys;
using EvilBrains.EvilStock.Tests.Trading212;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class NodeRealReaderTests
{
    private const string Own = "0x1111111111111111111111111111111111111111";

    private const string Other = "0x2222222222222222222222222222222222222222";

    private const string Coai = "0x0A8D6C86e1bcE73fE4D0bD531e1a567306836EA5";

    private const string Wepe = "0xccB365D2e11aE4D6d74715c680f56cf58bF4bF10";

    private const string Key = "testkey123";

    // 2026-01-05 12:00 UTC.
    private const long Time = 1_767_614_400;

    private static readonly FakeSourceKeyStore Keys = FakeSourceKeyStore.With(KeySource.NodeReal, Key);

    [Test]
    public async Task ADownloadRereadsTheDayBeforeTheBlockItLastReadInBothDirectionsAndBooksATransferListedTwiceOnce()
    {
        var client = new FakeNodeRealClient();

        client.Add(NodeRealDirection.From, [Sent('a', 1_000_100), Sent('b', 900_000)]);
        client.Add(NodeRealDirection.From, [Sent('b', 900_000), Sent('c', 850_000), Sent('d', 700_000)]);
        client.Add(NodeRealDirection.From, [Sent('e', 600_000)]);
        client.Add(NodeRealDirection.To, [Received('7', 1_000_300), Received('8', 500_000)]);

        var read = await new NodeRealReader(NodeRealChain.BnbSmartChain, client, Keys).Read(Own, JsonSerializer.Serialize(new BlockCursor(1_000_000)), CancellationToken.None);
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
    public async Task AnEthereumAddressIsReadFromTheEthereumNodeADayOfItsBlocksBackInEtherAndItsKnownTokens()
    {
        var client = new FakeNodeRealClient();

        client.Add(NodeRealDirection.From, [Sent('a', 1_000_100), Sent('b', 995_000), Sent('c', 990_000)]);
        client.Add(NodeRealDirection.To, [Token('d', 1_000_050, Wepe)], tokens: true);

        var read = await new NodeRealReader(NodeRealChain.Ethereum, client, Keys).Read(Own, JsonSerializer.Serialize(new BlockCursor(1_000_000)), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(client.Chains, Is.EquivalentTo([WalletNetwork.Ethereum]), "an Ethereum address is never asked of another node");
            Assert.That(read.Moves.Select(static move => (move.TransactionId[2], move.Coin)), Is.EquivalentTo([('a', "ETH"), ('b', "ETH"), ('d', "WEPE")]), "a transfer older than a day of Ethereum blocks is not read");
            Assert.That(read.Balances.Select(static balance => (balance.Coin, balance.Quantity)), Is.EquivalentTo([("ETH", 1.5m), ("WEPE", 2m)]));
        }
    }

    [Test]
    public async Task AnAddressReadFirstIsReadWhole()
    {
        var client = new FakeNodeRealClient();

        client.Add(NodeRealDirection.From, [Sent('a', 1_000_100)]);
        client.Add(NodeRealDirection.From, [Sent('b', 5)]);

        var read = await new NodeRealReader(NodeRealChain.BnbSmartChain, client, Keys).Read(Own, cursor: null, CancellationToken.None);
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

        Assert.That(async () => await new NodeRealReader(NodeRealChain.BnbSmartChain, client, Keys).Read(Own, cursor: null, CancellationToken.None), Throws.TypeOf<FormatException>(), "a source that pages in a circle is broken");
    }

    [Test]
    public async Task EachDirectionListsTheTransactionsAndCallsApartFromTheTokensOfTheKnownContracts()
    {
        var client = new FakeNodeRealClient();

        client.Add(NodeRealDirection.To, [Received('a', 1_000_100)]);
        client.Add(NodeRealDirection.To, [Token('b', 1_000_050, Coai), Token('c', 1_000_200, Other)], tokens: true);

        var read = await new NodeRealReader(NodeRealChain.BnbSmartChain, client, Keys).Read(Own, cursor: null, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(client.Asked, Is.EquivalentTo([(NodeRealDirection.From, ""), (NodeRealDirection.From, Coai), (NodeRealDirection.To, ""), (NodeRealDirection.To, Coai)]), "a token of another contract is never asked for");
            Assert.That(read.Moves.Select(static move => move.TransactionId[2]), Is.EquivalentTo(['a', 'b']), "a token of another contract is not booked, whatever the source lists");
            Assert.That(BlockCursor.FromOrDefault(read.Cursor), Is.EqualTo(1_000_200), "the cursor is the newest block listed");
        }
    }

    [Test]
    public void APageOfMoreTransfersThanAskedFailsTheRead()
    {
        var client = new FakeNodeRealClient();
        var transfers = Enumerable.Range(0, 1_001)
            .Select(static index => Received('a', 1_000_100) with { LogIndex = index })
            .ToArray();

        client.Add(NodeRealDirection.To, transfers);

        Assert.That(async () => await new NodeRealReader(NodeRealChain.BnbSmartChain, client, Keys).Read(Own, cursor: null, CancellationToken.None), Throws.TypeOf<FormatException>(), "a page holds at most the 1,000 transfers asked");
    }

    [TestCaseSource(nameof(OfAnotherShape))]
    public void ATransferOfAnotherShapeFailsTheRead(NodeRealTransfer transfer)
    {
        var client = new FakeNodeRealClient();

        client.Add(NodeRealDirection.From, [transfer]);

        Assert.That(async () => await new NodeRealReader(NodeRealChain.BnbSmartChain, client, Keys).Read(Own, cursor: null, CancellationToken.None), Throws.TypeOf<FormatException>());
    }

    [Test]
    public async Task TheBalancesAreOfBnbAndOfEachKnownToken()
    {
        var read = await new NodeRealReader(NodeRealChain.BnbSmartChain, new FakeNodeRealClient(), Keys).Read(Own, cursor: null, CancellationToken.None);

        Assert.That(read.Balances.Select(static balance => (balance.Coin, balance.Quantity)), Is.EquivalentTo([("BNB", 1.5m), ("COAI", 2m)]));
    }

    [Test]
    public async Task AContractFilterGoesOnlyIntoACallOfTokens()
    {
        using var handler = new FakeHandler();
        using var http = new HttpClient(handler);
        var client = new NodeRealClient(http, Keys);

        handler.Responses.Enqueue(FakeHandler.Json("""{"jsonrpc": "2.0", "id": 1, "result": {"transfers": []}}"""));
        handler.Responses.Enqueue(FakeHandler.Json("""{"jsonrpc": "2.0", "id": 1, "result": {"transfers": []}}"""));

        await client.ListTransfers(NodeRealChain.BnbSmartChain, Own, NodeRealDirection.To, contracts: null, pageKey: null, CancellationToken.None);
        await client.ListTransfers(NodeRealChain.BnbSmartChain, Own, NodeRealDirection.To, [Coai], pageKey: null, CancellationToken.None);

        var filters = new List<JsonElement>();

        foreach (var request in handler.Requests)
        {
            using var body = JsonDocument.Parse(await request.Content!.ReadAsStringAsync());

            filters.Add(body.RootElement.GetProperty("params")[0].Clone());
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(filters[0].GetProperty("category").EnumerateArray().Select(static category => category.GetString()), Is.EqualTo(["external", "internal"]));
            Assert.That(filters[0].TryGetProperty("contractAddresses", out _), Is.False, "a contract filter drops the transactions and calls");
            Assert.That(filters[1].GetProperty("category").EnumerateArray().Select(static category => category.GetString()), Is.EqualTo(["20"]));
            Assert.That(filters[1].GetProperty("contractAddresses").EnumerateArray().Select(static contract => contract.GetString()), Is.EqualTo([Coai]), "only the tokens of the known contracts are listed");
        }
    }

    [TestCase(WalletNetwork.Ethereum, "eth-mainnet")]
    [TestCase(WalletNetwork.BnbSmartChain, "bsc-mainnet")]
    public async Task TheKeyIsThePathOfARequestToTheNodeOfTheNetworkAndAnErrorOfTheNodeFailsTheCallWithoutIt(WalletNetwork network, string node)
    {
        using var handler = new FakeHandler();
        using var http = new HttpClient(handler);
        var chain = network == WalletNetwork.Ethereum ? NodeRealChain.Ethereum : NodeRealChain.BnbSmartChain;

        handler.Responses.Enqueue(FakeHandler.Json($$$"""{"jsonrpc": "2.0", "id": 1, "error": {"code": -32000, "message": "invalid key {{{Key}}}"}}"""));

        var thrown = await Assert.ThrowsAsync<HttpRequestException>(async () => await new NodeRealClient(http, Keys).ListTransfers(chain, Own, NodeRealDirection.To, contracts: null, pageKey: null, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(handler.Requests.Single().RequestUri!.AbsoluteUri, Is.EqualTo($"https://{node}.nodereal.io/v1/{Key}"));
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
        return new NodeRealTransfer(NodeRealTransfers.External, $"0x{block:x}", Time, "0x" + new string(hash, 64), Own, "0xde0b6b3a7640000", 1, Other, LogIndex: 0, TraceIndex: 0);
    }

    private static NodeRealTransfer Received(char hash, long block)
    {
        return new NodeRealTransfer(NodeRealTransfers.External, $"0x{block:x}", Time, "0x" + new string(hash, 64), Other, "0xde0b6b3a7640000", 1, Own, LogIndex: 0, TraceIndex: 0);
    }

    private static NodeRealTransfer Token(char hash, long block, string contract)
    {
        return Received(hash, block) with { Category = NodeRealTransfers.Token, ContractAddress = contract };
    }

    private sealed class FakeNodeRealClient : INodeRealClient
    {
        private readonly Dictionary<(NodeRealDirection Direction, bool Tokens), Queue<NodeRealTransfer[]>> pages = [];

        /// <summary>
        /// Every page names the same next page.
        /// </summary>
        public bool Repeat { get; init; }

        /// <summary>
        /// The direction and the contracts of every first page asked, none for the transactions and calls.
        /// </summary>
        public List<(NodeRealDirection Direction, string Contracts)> Asked { get; } = [];

        /// <summary>
        /// The networks of every request.
        /// </summary>
        public HashSet<WalletNetwork> Chains { get; } = [];

        public Task<bool> CheckKey(string key, CancellationToken token)
        {
            return Task.FromResult(true);
        }

        public void Add(NodeRealDirection direction, NodeRealTransfer[] transfers, bool tokens = false)
        {
            if (!this.pages.TryGetValue((direction, tokens), out var queue))
            {
                queue = [];
                this.pages[(direction, tokens)] = queue;
            }

            queue.Enqueue(transfers);
        }

        public int Left(NodeRealDirection direction)
        {
            return this.pages[(direction, false)].Count;
        }

        public Task<NodeRealPage> ListTransfers(NodeRealChain chain, string address, NodeRealDirection direction, IReadOnlyList<string>? contracts, string? pageKey, CancellationToken token)
        {
            this.Chains.Add(chain.Network);

            if (pageKey is null)
                this.Asked.Add((direction, string.Join(',', contracts ?? [])));

            if (!this.pages.TryGetValue((direction, contracts is not null), out var queue) || queue.Count == 0)
                return Task.FromResult(new NodeRealPage([]));

            var transfers = this.Repeat ? queue.Peek() : queue.Dequeue();
            var next = this.Repeat || queue.Count > 0 ? "page" + queue.Count.ToString(CultureInfo.InvariantCulture) : "";

            return Task.FromResult(new NodeRealPage(transfers, next));
        }

        public Task<NodeRealReceipt> GetReceipt(NodeRealChain chain, string hash, CancellationToken token)
        {
            this.Chains.Add(chain.Network);

            return Task.FromResult(new NodeRealReceipt("0x5208", "0x0"));
        }

        public Task<string> GetBalance(NodeRealChain chain, string address, CancellationToken token)
        {
            this.Chains.Add(chain.Network);

            return Task.FromResult("0x14d1120d7b160000");
        }

        public Task<string> GetTokenBalance(NodeRealChain chain, string contract, string address, CancellationToken token)
        {
            this.Chains.Add(chain.Network);

            return Task.FromResult(string.Equals(contract, Coai, StringComparison.OrdinalIgnoreCase) || string.Equals(contract, Wepe, StringComparison.OrdinalIgnoreCase) ? "0x0000000000000000000000000000000000000000000000001bc16d674ec80000" : "0x0");
        }
    }
}
