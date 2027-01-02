using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Business.Wallets.Solana;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trezor;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Solana;
using EvilBrains.EvilStock.Tests.Trading212;
using NBitcoin.DataEncoders;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class SolanaTests
{
    private const string Own = "3LXpVbGuTT5R7XH6xePeBJb753AgEKKCrbgGgetUc3ZH";

    private const string Other = "11111111111111111111111111111111";

    // 2026-01-05 12:00 UTC.
    private const long BlockTime = 1_767_614_400;

    private static readonly DateOnly Day = new(2026, 1, 5);

    [Test]
    public void ATransactionBooksTheChangeOfTheAddressAndThePayerItsFeeApart()
    {
        var sent = SolanaBooking.Book(Own, new SolanaSignature(Signature(1), 1), Transaction([Own, Other], fee: 5_000, pre: [2_000_000_000, 0], post: [1_499_995_000, 500_000_000]));
        var received = SolanaBooking.Book(Own, new SolanaSignature(Signature(2), 1), Transaction([Other, Own], fee: 5_000, pre: [1_000_000_000, 0], post: [749_995_000, 250_000_000]));
        var failed = SolanaBooking.Book(Own, new SolanaSignature(Signature(3), 1), Transaction([Own, Other], fee: 5_000, pre: [1_000_000_000, 0], post: [999_995_000, 0]));
        var foreign = SolanaBooking.Book(Own, new SolanaSignature(Signature(4), 1), Transaction([Other], fee: 5_000, pre: [1_000_000_000], post: [999_995_000]));

        ChainMove[] expected =
        [
            new ChainMove(Signature(1), Day, "SOL", TransactionKind.Fee, -0.000005m, ""),
            new ChainMove(Signature(1), Day, "SOL", TransactionKind.TransferOut, -0.5m, ""),
        ];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(sent, Is.EquivalentTo(expected));
            Assert.That(received, Is.EqualTo([new ChainMove(Signature(2), Day, "SOL", TransactionKind.TransferIn, 0.25m, Own)]), "only the payer pays the fee");
            Assert.That(failed.Select(static move => move.Kind), Is.EqualTo([TransactionKind.Fee]), "a failed transaction costs only its fee");
            Assert.That(foreign, Is.Empty);
            Assert.That(received.Single().DedupeKey, Is.EqualTo(TrezorBooking.DedupeKey(Signature(2), "SOL", TransactionKind.TransferIn, Own)));
        }
    }

    [Test]
    public void ATransactionWhoseBalancesDoNotFollowItsAccountsIsRejected()
    {
        Assert.That(static () => SolanaBooking.Book(Own, new SolanaSignature(Signature(1), 1), Transaction([Own, Other], fee: 5_000, pre: [1], post: [1, 2])), Throws.TypeOf<FormatException>());
    }

    [Test]
    public async Task ADownloadReadsTheOldest200NewTransactionsAndTheNextOneGoesOnFromThem()
    {
        var client = new FakeSolanaClient();

        for (var index = 1; index <= SolanaClient.PageSize + 5; index++)
            client.Receive(Signature(index));

        var reads = new List<WalletRead>();
        string? cursor = null;

        for (var download = 0; download < 6; download++)
        {
            var read = await new SolanaReader(client).Read(Own, cursor, CancellationToken.None);

            reads.Add(read);
            cursor = read.Cursor;
        }

        var booked = reads.SelectMany(static read => read.Moves).Select(static move => move.TransactionId).ToList();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(reads[0].Moves.Select(static move => move.TransactionId), Is.EquivalentTo(Enumerable.Range(1, 200).Select(Signature)), "the oldest transactions come first");
            Assert.That(booked, Is.EquivalentTo(Enumerable.Range(1, SolanaClient.PageSize + 5).Select(Signature)), "every transaction is read once across the downloads");
            Assert.That(reads[0].Balances.Single(), Is.EqualTo(new CoinBalance("SOL", 1.5m)));
        }
    }

    [Test]
    public async Task ATransactionOfVersion1IsAskedForAndRead()
    {
        var handler = new FakeHandler();

        var answer = $$"""
            {"jsonrpc":"2.0","id":1,"result":{"slot":1,"blockTime":{{BlockTime}},"version":1,
              "meta":{"fee":5000,"preBalances":[1000000000,0],"postBalances":[749995000,250000000]},
              "transaction":{"signatures":["{{Signature(1)}}"],"message":{"accountKeys":[{"pubkey":"{{Other}}","signer":true},{"pubkey":"{{Own}}","signer":false}],"instructions":[],"transactionConfig":{} } } } }
            """;

        handler.Responses.Enqueue(FakeHandler.Json(answer));

        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://node.example/") };

        var transaction = await new SolanaClient(http).GetTransaction(Signature(1), CancellationToken.None);
        var request = await handler.Requests.Single().Content!.ReadAsStringAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(request, Does.Contain("\"maxSupportedTransactionVersion\":1"), "a node refuses a version above the one asked for");
            Assert.That(SolanaBooking.Book(Own, new SolanaSignature(Signature(1), 1), transaction!).Single().Quantity, Is.EqualTo(0.25m));
        }
    }

    private static string Signature(int number)
    {
        var bytes = new byte[64];

        BitConverter.TryWriteBytes(bytes, number);
        bytes[63] = 1;

        return Encoders.Base58.EncodeData(bytes);
    }

    private static SolanaTransaction Transaction(string[] accounts, long fee, long[] pre, long[] post)
    {
        return new SolanaTransaction(1, new SolanaMeta(fee, pre, post), new SolanaBody(new SolanaMessage(accounts.Select(static account => new SolanaAccountKey(account)).ToArray())), BlockTime);
    }

    private sealed class FakeSolanaClient : ISolanaClient
    {
        // Newest first.
        private readonly List<string> signatures = [];

        public void Receive(string signature)
        {
            this.signatures.Insert(0, signature);
        }

        public Task<List<SolanaSignature>> ListSignatures(string address, string? before, string? until, CancellationToken token)
        {
            var start = before is null ? 0 : this.signatures.IndexOf(before) + 1;
            var end = until is null ? this.signatures.Count : this.signatures.IndexOf(until);

            return Task.FromResult(this.signatures.Take(end).Skip(start).Take(SolanaClient.PageSize).Select(static signature => new SolanaSignature(signature, 1)).ToList());
        }

        public Task<SolanaTransaction?> GetTransaction(string signature, CancellationToken token)
        {
            return Task.FromResult<SolanaTransaction?>(Transaction([Other, Own], fee: 5_000, pre: [1_000_000_000, 0], post: [999_994_000, 1_000]));
        }

        public Task<long> GetBalance(string address, CancellationToken token)
        {
            return Task.FromResult(1_500_000_000L);
        }
    }
}
