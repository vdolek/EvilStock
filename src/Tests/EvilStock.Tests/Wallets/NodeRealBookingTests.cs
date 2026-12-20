using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.NodeReal;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class NodeRealBookingTests
{
    private const string Own = "0xaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";

    private const string Other = "0x2222222222222222222222222222222222222222";

    private const string Router = "0x3333333333333333333333333333333333333333";

    private const string Coai = "0x0a8d6c86e1bce73fe4d0bd531e1a567306836ea5";

    private const string Unknown = "0x4444444444444444444444444444444444444444";

    private const string Bnb = "0x0000000000000000000000000000000000000000";

    // 2026-01-05 12:00 UTC.
    private const long Time = 1_767_614_400;

    private const long GasPrice = 100_000_000;

    private static readonly string Failed = "0x" + new string('1', 64);

    private static readonly string Swap = "0x" + new string('2', 64);

    private static readonly string Receipt = "0x" + new string('3', 64);

    private static readonly string Self = "0x" + new string('4', 64);

    private static readonly string Approval = "0x" + new string('5', 64);

    private static readonly string Refund = "0x" + new string('6', 64);

    [Test]
    public void EachTransactionBooksWhatReachesOrLeavesTheAddressAndTheGasItPaid()
    {
        // The address in its stored form, with the EIP-55 checksum; NodeReal lists it in lower case.
        var own = WalletAddressFormat.CanonicalOrDefault(WalletNetwork.BnbSmartChain, Own)!;

        NodeRealTransfer[] transfers =
        [
            External(Failed, Own, Other, "0xde0b6b3a7640000", status: 0),
            External(Swap, Own, Router, "0x6f05b59d3b20000"),
            Token(Swap, Coai, Router, Own, "0x00000000000000000000000000000000000000000000006c6b935b8bbd400000"),
            Token(Swap, Unknown, Router, Own, "0x1bc16d674ec80000"),
            External(Receipt, Other, Own, "0xde0b6b3a7640000"),
            External(Self, Own, Own, "0x2c68af0bb140000"),
            External(Approval, Own, Coai, "0x0"),
            new NodeRealTransfer(NodeRealTransfers.Internal, "0x10", Time, Refund, Router, "0x429d069189e0000", 1, Own, LogIndex: 0, TraceIndex: 2),
        ];

        var receipts = Receipts((Failed, 21_000), (Swap, 150_000), (Self, 21_000), (Approval, 46_000));
        var moves = EvmBooking.Book(own, NodeRealTransfers.Transfers(WalletNetwork.BnbSmartChain, transfers), NodeRealTransfers.Fees(WalletNetwork.BnbSmartChain, transfers, own, receipts));
        var day = new DateOnly(2026, 1, 5);

        ChainMove[] expected =
        [
            new ChainMove(Failed, day, "BNB", TransactionKind.Fee, -0.0000021m, ""),
            new ChainMove(Swap, day, "BNB", TransactionKind.Fee, -0.000015m, ""),
            new ChainMove(Swap, day, "BNB", TransactionKind.TransferOut, -0.5m, ""),
            new ChainMove(Swap, day, "COAI", TransactionKind.TransferIn, 2000m, own),
            new ChainMove(Receipt, day, "BNB", TransactionKind.TransferIn, 1m, own),
            new ChainMove(Self, day, "BNB", TransactionKind.Fee, -0.0000021m, ""),
            new ChainMove(Approval, day, "BNB", TransactionKind.Fee, -0.0000046m, ""),
            new ChainMove(Refund, day, "BNB", TransactionKind.TransferIn, 0.3m, own),
        ];

        Assert.That(moves, Is.EquivalentTo(expected), "a failed or self transaction costs only its gas, the sender pays the gas, a call moves BNB, and a token counts only by its contract");
    }

    [Test]
    public void ATransactionSentWithoutAReceiptIsRejected()
    {
        NodeRealTransfer[] transfers = [External(Swap, Own, Router, "0x0")];

        Assert.That(() => NodeRealTransfers.Fees(WalletNetwork.BnbSmartChain, transfers, Own, Receipts()), Throws.TypeOf<FormatException>(), "a fee is never dropped");
    }

    [TestCase("0x0", "0")]
    [TestCase("0x1", "0.000000000000000001")]
    [TestCase("0x0000000000000000000000000000000000000000000000000de0b6b3a7640000", "1")]
    public void AHexadecimalAmountOfUnitsIsAQuantityOfTheCoin(string units, string expected)
    {
        Assert.That(EvmBooking.HexQuantity(units, 18), Is.EqualTo(decimal.Parse(expected, CultureInfo.InvariantCulture)));
    }

    [TestCase("")]
    [TestCase("0x")]
    [TestCase("de0b6b3a7640000")]
    [TestCase("0x-1")]
    [TestCase("0xg")]
    [TestCase("0x00000000000000000000000000000000000000000000000000000000000000001")]
    [TestCase("0x204fce5e3e25026110000001")]
    public void AHexadecimalAmountOfAnotherShapeOrBeyondRangeIsRejected(string units)
    {
        Assert.That(() => EvmBooking.HexQuantity(units, 18), Throws.TypeOf<FormatException>());
    }

    private static NodeRealTransfer External(string hash, string from, string to, string value, int status = 1)
    {
        return new NodeRealTransfer(NodeRealTransfers.External, "0x10", Time, hash, from, value, status, to, Bnb, LogIndex: 0, TraceIndex: 0);
    }

    private static Dictionary<string, NodeRealReceipt> Receipts(params (string Hash, long GasUsed)[] gas)
    {
        return gas.ToDictionary(static entry => entry.Hash, static entry => new NodeRealReceipt($"0x{entry.GasUsed:x}", $"0x{GasPrice:x}"), StringComparer.Ordinal);
    }

    private static NodeRealTransfer Token(string hash, string contract, string from, string to, string value)
    {
        return new NodeRealTransfer(NodeRealTransfers.Token, "0x10", Time, hash, from, value, 1, to, contract, LogIndex: 3, TraceIndex: 0);
    }
}
