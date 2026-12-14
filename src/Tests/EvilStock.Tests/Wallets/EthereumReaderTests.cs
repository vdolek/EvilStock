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
    public async Task ADownloadReadsTheListsFromTheBlockItLastReadAndWaitsForAPendingTransaction()
    {
        var client = new FakeBlockscoutClient();

        client.Pages.Enqueue([Receipt('a', block: null), Receipt('b', 120)]);
        client.Pages.Enqueue([Receipt('c', 100), Receipt('d', 90)]);
        client.Pages.Enqueue([Receipt('e', 80)]);

        var read = await new EthereumReader(client).Read(Own, JsonSerializer.Serialize(new BlockCursor(100)), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(read.Moves.Select(static move => move.TransactionId[2]), Is.EquivalentTo(['b', 'c']), "the block last read is read again, an older one and a pending transaction are not");
            Assert.That(client.Pages, Has.Count.EqualTo(1), "the pages stop at the first older block");
            Assert.That(BlockCursor.FromOrDefault(read.Cursor), Is.EqualTo(120));
        }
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

    private sealed class FakeBlockscoutClient : IBlockscoutClient
    {
        public Queue<IReadOnlyList<BlockscoutTransaction>> Pages { get; } = [];

        public List<BlockscoutTokenBalance> Balances { get; } = [];

        public Task<BlockscoutAddress> GetAddress(string address, CancellationToken token)
        {
            return Task.FromResult(new BlockscoutAddress(address, "1500000000000000000"));
        }

        public Task<BlockscoutPage<T>> GetPage<T>(string address, BlockscoutList list, IReadOnlyDictionary<string, JsonElement>? next, CancellationToken token)
        {
            if (list != BlockscoutList.Transactions || this.Pages.Count == 0)
                return Task.FromResult(new BlockscoutPage<T>([]));

            var items = this.Pages.Dequeue().Cast<T>().ToList();
            var more = this.Pages.Count > 0 ? new Dictionary<string, JsonElement>(StringComparer.Ordinal) { ["page"] = JsonSerializer.SerializeToElement(this.Pages.Count) } : null;

            return Task.FromResult(new BlockscoutPage<T>(items, more));
        }

        public Task<List<BlockscoutTokenBalance>> ListTokenBalances(string address, CancellationToken token)
        {
            return Task.FromResult(this.Balances);
        }
    }
}
