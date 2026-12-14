using System.Text.Json;
using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Business.Wallets.Xrp;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trezor;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Xrp;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class XrpTests
{
    private const string Own = "rw9is2ci5BVAnbnTnEragmZNZWbjDP4Sba";

    private const string Other = "rrrrrrrrrrrrrrrrrrrrrhoLvTp";

    // 2026-01-05 12:00 UTC in seconds from 2000-01-01.
    private const long Date = 820_929_600;

    private static readonly DateOnly Day = new(2026, 1, 5);

    [Test]
    public void ATransactionBooksTheChangeOfTheAccountAndTheSenderItsFeeApart()
    {
        var sent = XrpBooking.Book(Own, Entry(Hash('1'), Own, Modified(Own, "100000000", "79999988"), Modified(Other, "0", "20000000")));
        var received = XrpBooking.Book(Own, Entry(Hash('2'), Other, Modified(Own, "100000000", "105000000"), TrustLine()));
        var funded = XrpBooking.Book(Own, Entry(Hash('3'), Other, new XrplAffectedNode(CreatedNode: new XrplNode("AccountRoot", NewFields: Fields(Own, "30000000")))));
        var failed = XrpBooking.Book(Own, Entry(Hash('5'), Own, Modified(Own, "100000000", "99999988")));
        var pending = XrpBooking.Book(Own, Entry(Hash('4'), Other, Modified(Own, "100000000", "105000000")) with { Validated = false });

        ChainMove[] expected =
        [
            new ChainMove(Hash('1'), Day, "XRP", TransactionKind.Fee, -0.000012m, ""),
            new ChainMove(Hash('1'), Day, "XRP", TransactionKind.TransferOut, -20m, ""),
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sent, Is.EquivalentTo(expected));
            Assert.That(received, Is.EqualTo([new ChainMove(Hash('2'), Day, "XRP", TransactionKind.TransferIn, 5m, Own)]), "a trust line is no XRP");
            Assert.That(funded.Single().Quantity, Is.EqualTo(30m), "the payment that creates the account brings its whole balance");
            Assert.That(failed.Select(static move => move.Kind), Is.EqualTo([TransactionKind.Fee]), "a failed transaction costs only its fee");
            Assert.That(pending, Is.Empty, "a transaction not yet validated waits");
            Assert.That(received.Single().DedupeKey, Is.EqualTo(TrezorBooking.DedupeKey(Hash('2'), "XRP", TransactionKind.TransferIn, Own)));
        }
    }

    [Test]
    public async Task ADownloadPagesByTheMarkerFromTheLedgerItLastReadAndFailsOnARepeatedMarker()
    {
        var client = new FakeXrplClient();

        client.Pages.Enqueue(new XrplAccountTransactions([Entry(Hash('1'), Other, Modified(Own, "0", "1000000"), ledger: 120)], JsonSerializer.SerializeToElement(new { ledger = 100, seq = 1 })));
        client.Pages.Enqueue(new XrplAccountTransactions([Entry(Hash('2'), Other, Modified(Own, "0", "1000000"), ledger: 100)]));

        var read = await new XrpReader(client).Read(Own, JsonSerializer.Serialize(new BlockCursor(100)), CancellationToken.None);

        var looping = new FakeXrplClient { Repeat = true };

        looping.Pages.Enqueue(new XrplAccountTransactions([], JsonSerializer.SerializeToElement(new { ledger = 100, seq = 1 })));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(read.Moves.Select(static move => move.TransactionId), Is.EquivalentTo([Hash('1'), Hash('2')]));
            Assert.That(client.From, Is.EqualTo(100), "the ledger last read is read again");
            Assert.That(BlockCursor.FromOrDefault(read.Cursor), Is.EqualTo(120));
            Assert.That(async () => await new XrpReader(looping).Read(Own, cursor: null, CancellationToken.None), Throws.TypeOf<FormatException>(), "a server that pages in a circle is broken");
        }
    }

    [Test]
    public async Task AnAccountNeverFundedHasNothing()
    {
        var client = new FakeXrplClient { Missing = true };

        var read = await new XrpReader(client).Read(Own, cursor: null, CancellationToken.None);

        Assert.That(read.Balances.Single(), Is.EqualTo(new CoinBalance("XRP", 0m)));
    }

    private static string Hash(char digit)
    {
        return new string(digit, 64);
    }

    private static XrplFields Fields(string account, string drops)
    {
        return new XrplFields(account, JsonSerializer.SerializeToElement(drops));
    }

    private static XrplAffectedNode Modified(string account, string before, string after)
    {
        return new XrplAffectedNode(ModifiedNode: new XrplNode("AccountRoot", FinalFields: Fields(account, after), PreviousFields: new XrplFields(Balance: JsonSerializer.SerializeToElement(before))));
    }

    private static XrplAffectedNode TrustLine()
    {
        var balance = JsonSerializer.SerializeToElement(new { currency = "USD", value = "5" });

        return new XrplAffectedNode(ModifiedNode: new XrplNode("RippleState", FinalFields: new XrplFields(Balance: balance), PreviousFields: new XrplFields(Balance: balance)));
    }

    private static XrplEntry Entry(string hash, string sender, params XrplAffectedNode[] nodes)
    {
        return Entry(hash, sender, nodes[0], 100, nodes[1..]);
    }

    private static XrplEntry Entry(string hash, string sender, XrplAffectedNode node, long ledger, params XrplAffectedNode[] more)
    {
        return new XrplEntry(new XrplMeta([node, .. more]), new XrplTransaction(sender, "12", hash, Date, ledger), Validated: true);
    }

    private sealed class FakeXrplClient : IXrplClient
    {
        public Queue<XrplAccountTransactions> Pages { get; } = [];

        public bool Repeat { get; init; }

        public bool Missing { get; init; }

        public long? From { get; private set; }

        public Task<XrplAccountTransactions> ListTransactions(string address, long? fromLedger, JsonElement? marker, CancellationToken token)
        {
            this.From = fromLedger;

            if (this.Missing)
                return Task.FromResult(new XrplAccountTransactions(Error: "actNotFound"));

            return Task.FromResult(this.Repeat ? this.Pages.Peek() : this.Pages.Dequeue());
        }

        public Task<XrplAccountInfo> GetAccount(string address, CancellationToken token)
        {
            return Task.FromResult(this.Missing ? new XrplAccountInfo(Error: "actNotFound") : new XrplAccountInfo(new XrplAccountData("1000000")));
        }
    }
}
