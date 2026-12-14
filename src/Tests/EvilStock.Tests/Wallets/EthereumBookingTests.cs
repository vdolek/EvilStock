using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trezor;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Ethereum;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class EthereumBookingTests
{
    private const string Own = "0x1111111111111111111111111111111111111111";

    private const string Other = "0x2222222222222222222222222222222222222222";

    private const string Wepe = "0xccB365D2e11aE4D6d74715c680f56cf58bF4bF10";

    private const string Unknown = "0x3333333333333333333333333333333333333333";

    private const long Block = 20_000_000;

    // 2026-01-05 12:00 UTC.
    private static readonly DateTimeOffset Time = new(2026, 1, 5, 12, 0, 0, TimeSpan.Zero);

    private static readonly string Receipt = "0x" + new string('1', 64);

    private static readonly string Payment = "0x" + new string('2', 64);

    private static readonly string Failed = "0x" + new string('3', 64);

    private static readonly string Self = "0x" + new string('4', 64);

    private static readonly string Swap = "0x" + new string('5', 64);

    [Test]
    public void EachTransactionBooksWhatReachesOrLeavesTheAddressAndTheFeeItPaid()
    {
        BlockscoutTransaction[] transactions =
        [
            Transaction(Receipt, Other, Own, "1000000000000000000", fee: "21000"),
            Transaction(Payment, Own, Other, "250000000000000000", fee: "42000"),
            Transaction(Failed, Own, Other, "900000000000000000", fee: "63000", status: "error"),
            Transaction(Self, Own, Own, "500000000000000000", fee: "84000"),
            Transaction(Swap, Own, Unknown, "0", fee: "105000"),
        ];
        BlockscoutInternalTransaction[] calls =
        [
            new(Swap, Block, Time, Success: true, "999", Index: 0, new BlockscoutAccount(Own)),
            new(Swap, Block, Time, Success: true, "300000000000000000", Index: 1, new BlockscoutAccount(Own)),
            new(Swap, Block, Time, Success: false, "700000000000000000", Index: 2, new BlockscoutAccount(Own)),
            new(Self, Block, Time, Success: true, "100000000000000000", Index: 1, new BlockscoutAccount(Other), new BlockscoutAccount(Own)),
        ];
        BlockscoutTokenTransfer[] tokens =
        [
            Token(Swap, Wepe, "2000000000000000000000"),
            Token(Swap, Wepe, "3000000000000000000000"),
            Token(Swap, Unknown, "5000000000000000000000"),
        ];

        var moves = EvmBooking.Book(Own, BlockscoutTransfers.Transfers(transactions, calls, tokens), BlockscoutTransfers.Fees(transactions, Own));
        var day = new DateOnly(2026, 1, 5);

        ChainMove[] expected =
        [
            new ChainMove(Receipt, day, "ETH", TransactionKind.TransferIn, 1m, Own),
            new ChainMove(Payment, day, "ETH", TransactionKind.TransferOut, -0.25m, ""),
            new ChainMove(Payment, day, "ETH", TransactionKind.Fee, -0.000000000000042m, ""),
            new ChainMove(Failed, day, "ETH", TransactionKind.Fee, -0.000000000000063m, ""),
            new ChainMove(Self, day, "ETH", TransactionKind.Fee, -0.000000000000084m, ""),
            new ChainMove(Self, day, "ETH", TransactionKind.TransferOut, -0.1m, ""),
            new ChainMove(Swap, day, "ETH", TransactionKind.Fee, -0.000000000000105m, ""),
            new ChainMove(Swap, day, "ETH", TransactionKind.TransferIn, 0.3m, Own),
            new ChainMove(Swap, day, "WEPE", TransactionKind.TransferIn, 5000m, Own),
        ];

        Assert.That(moves, Is.EquivalentTo(expected), "a failed or self transaction costs only its fee, a call from the address pays out, the first call is the transaction, a token counts only by its contract, and the parts of one coin are summed");
    }

    [Test]
    public void AReceiptHasTheKeyOfItsExportRow()
    {
        var moves = EvmBooking.Book(Own, BlockscoutTransfers.Transfers([Transaction(Receipt, Other, Own, "1000000000000000000")], [], []), []);

        Assert.That(moves.Single().DedupeKey, Is.EqualTo(TrezorBooking.DedupeKey(Receipt, "ETH", TransactionKind.TransferIn, Own)));
    }

    [TestCase("1", "0.000000000000000001")]
    [TestCase("10000000000000000000000000000", "10000000000")]
    public void AnAmountOfUnitsIsAQuantityOfTheCoin(string units, string expected)
    {
        Assert.That(EvmBooking.Quantity(units, 18), Is.EqualTo(decimal.Parse(expected, CultureInfo.InvariantCulture)));
    }

    [TestCase("")]
    [TestCase("-1")]
    [TestCase("1.5")]
    [TestCase("1e18")]
    [TestCase("10000000000000000000000000001")]
    [TestCase("100000000000000000000000000000")]
    public void AnAmountThatIsNotAWholeNumberInRangeIsRejected(string units)
    {
        Assert.That(() => EvmBooking.Quantity(units, 18), Throws.TypeOf<FormatException>());
    }

    private static BlockscoutTransaction Transaction(string hash, string from, string to, string value, string? fee = null, string status = "ok")
    {
        return new BlockscoutTransaction(hash, value, new BlockscoutAccount(from), Block, Time, status, fee is null ? null : new BlockscoutFee(fee), new BlockscoutAccount(to));
    }

    private static BlockscoutTokenTransfer Token(string hash, string contract, string value)
    {
        return new BlockscoutTokenTransfer(hash, Block, Time, new BlockscoutToken(contract), new BlockscoutTotal(value), new BlockscoutAccount(Other), new BlockscoutAccount(Own));
    }
}
