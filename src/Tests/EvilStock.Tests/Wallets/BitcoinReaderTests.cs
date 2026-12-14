using System.Text.Json;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Business.Wallets.Bitcoin;
using EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class BitcoinReaderTests
{
    // The account of the BIP 84 test vector.
    private const string Zpub = "zpub6rFR7y4Q2AijBEqTUquhVz398htDFrtymD9xYYfG1m4wAcvPhXNfE3EfH1r1ADqtfSdVCToUG868RvUUkgDKf31mGDtKsAYz2oz2AGutZYs";


    // An address of the same test account far beyond its gap, so never its own.
    private static readonly string Other = WalletAddressFormat.BitcoinAddress(WalletAddressFormat.BitcoinAccountKey(Zpub), change: false, 1_000);

    private static readonly string Receipt1 = new('1', 64);

    private static readonly string Receipt2 = new('2', 64);

    private static readonly string Receipt3 = new('3', 64);

    // 2026-01-05 12:00 UTC.
    private const long BlockTime = 1_767_614_400;

    [Test]
    public async Task TheReaderFindsAddressesBeyondAGapShorterThan20AndRereadsOnlyAnAddressThatChanged()
    {
        var account = WalletAddressFormat.BitcoinAccountKey(Zpub);
        var first = WalletAddressFormat.BitcoinAddress(account, change: false, 0);
        var late = WalletAddressFormat.BitcoinAddress(account, change: false, 19);
        var client = new FakeMempoolClient();

        client.Receive(first, Receipt1, 10_000_000);
        client.Receive(late, Receipt2, 5_000_000);

        var whole = await new BitcoinReader(client).Read(Zpub, cursor: null, CancellationToken.None);
        var derived = client.Derived.Count;

        client.Receive(first, Receipt3, 1_000_000);
        var next = await new BitcoinReader(client).Read(Zpub, whole.Cursor, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(whole.Moves.Select(static move => move.TransactionId), Is.EquivalentTo([Receipt1, Receipt2]), "an address after 19 unused ones is read");
            Assert.That(whole.Balances.Single().Quantity, Is.EqualTo(0.15m));
            Assert.That(next.Moves.Select(static move => move.TransactionId), Is.EquivalentTo([Receipt1, Receipt3]), "a download rereads only an address that changed");
            Assert.That(derived, Is.EqualTo(19 + 1 + 20 + 20), "the reader stops after 20 unused addresses of each chain");
        }
    }

    [Test]
    public async Task AnAddressWhoseNewestTransactionChangedIsReadWhole()
    {
        var account = WalletAddressFormat.BitcoinAccountKey(Zpub);
        var first = WalletAddressFormat.BitcoinAddress(account, change: false, 0);
        var client = new FakeMempoolClient();

        client.Receive(first, Receipt1, 10_000_000);
        client.Receive(first, Receipt2, 10_000_000);

        var cursor = JsonSerializer.Serialize(new BitcoinCursor(new(StringComparer.Ordinal) { ["0/0"] = new BitcoinAddressMark(2, Receipt3) }));
        var read = await new BitcoinReader(client).Read(Zpub, cursor, CancellationToken.None);

        Assert.That(read.Moves.Select(static move => move.TransactionId), Is.EquivalentTo([Receipt1, Receipt2]), "a reorganised address is read again");
    }

    [Test]
    public void AnAddressListingFewerTransactionsThanItCountsFailsTheRead()
    {
        var account = WalletAddressFormat.BitcoinAccountKey(Zpub);
        var first = WalletAddressFormat.BitcoinAddress(account, change: false, 0);
        var client = new FakeMempoolClient { Hidden = 1 };

        client.Receive(first, Receipt1, 10_000_000);
        client.Receive(first, Receipt2, 10_000_000);

        Assert.That(async () => await new BitcoinReader(client).Read(Zpub, cursor: null, CancellationToken.None), Throws.TypeOf<FormatException>(), "a download never books part of an address and moves on");
    }

    private sealed class FakeMempoolClient : IMempoolClient
    {
        private readonly Dictionary<string, List<MempoolTransaction>> transactions = [with(StringComparer.Ordinal)];

        public List<string> Derived { get; } = [];

        /// <summary>
        /// The oldest transactions of every address left out of its pages.
        /// </summary>
        public int Hidden { get; init; }

        public void Receive(string address, string txid, long value)
        {
            var transaction = new MempoolTransaction(
                txid,
                [new MempoolInput(new MempoolOutput(value + 1_000, Other))],
                [new MempoolOutput(value, address)],
                1_000,
                new MempoolStatus(Confirmed: true, BlockTime));

            if (!this.transactions.TryGetValue(address, out var list))
            {
                list = [];
                this.transactions[address] = list;
            }

            list.Insert(0, transaction);
        }

        public Task<MempoolAddress> GetAddress(string address, CancellationToken token)
        {
            this.Derived.Add(address);

            var list = this.transactions.GetValueOrDefault(address) ?? [];
            var funded = list.Sum(static transaction => transaction.Vout.Sum(static output => output.Value));

            return Task.FromResult(new MempoolAddress(new MempoolStats(funded, 0, list.Count)));
        }

        public Task<List<MempoolTransaction>> ListTransactions(string address, string? afterTxid, CancellationToken token)
        {
            var list = this.transactions.GetValueOrDefault(address) ?? [];
            var start = afterTxid is null ? 0 : list.FindIndex(transaction => string.Equals(transaction.Txid, afterTxid, StringComparison.Ordinal)) + 1;

            return Task.FromResult(list.Take(list.Count - this.Hidden).Skip(start).Take(25).ToList());
        }
    }
}
