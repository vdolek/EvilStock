using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trezor;
using EvilBrains.EvilStock.Domain.Wallets;
using EvilBrains.EvilStock.Domain.Wallets.Bitcoin;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class BitcoinBookingTests
{
    private const string OwnA = "bc1qcr8te4kr609gcawutmrza0j4xv80jy8z306fyu";

    private const string OwnB = "bc1qnjg0jd8228aq7egyzacy8cys3knf9xvrerkf9g";

    private const string Change = "bc1q8c6fshw2dlwun7ekn9qwf37cu2rn755upcp6el";


    // An address of the BIP 84 test account far beyond its gap.
    private static readonly string Other = WalletAddressFormat.BitcoinAddress(
        WalletAddressFormat.BitcoinAccountKey("zpub6rFR7y4Q2AijBEqTUquhVz398htDFrtymD9xYYfG1m4wAcvPhXNfE3EfH1r1ADqtfSdVCToUG868RvUUkgDKf31mGDtKsAYz2oz2AGutZYs"),
        change: false,
        1_000);

    // 2026-01-05 12:00 UTC.
    private const long BlockTime = 1_767_614_400;

    private static readonly HashSet<string> Own = new([OwnA, OwnB, Change], StringComparer.Ordinal);

    [Test]
    public void AReceiptBringsInItsOutputsToTheWalletKnownByTheLeastAddress()
    {
        var receipt = Transaction("a1", [Output(Other, 90_000_000)], [Output(OwnB, 30_000_000), Output(OwnA, 20_000_000), Output(Other, 39_990_000)], 10_000);

        var moves = BitcoinBooking.Book([receipt], Own);

        Assert.That(moves, Is.EqualTo([new ChainMove("a1", new DateOnly(2026, 1, 5), "BTC", TransactionKind.TransferIn, 0.5m, OwnA)]).AsCollection);
    }

    [Test]
    public void ASpendPaysItsFeeAndTakesOutWhatDoesNotComeBack()
    {
        var spend = Transaction("b2", [Output(OwnA, 50_000_000)], [Output(Other, 20_000_000), Output(Change, 29_990_000)], 10_000);
        var toItself = Transaction("c3", [Output(OwnB, 1_000_000)], [Output(Change, 995_000)], 5_000);

        var moves = BitcoinBooking.Book([spend, toItself], Own);

        Assert.That(
            moves.Select(static move => (move.TransactionId, move.Kind, move.Quantity, move.Address)),
            Is.EqualTo(
            [
                ("b2", TransactionKind.Fee, -0.0001m, ""),
                ("b2", TransactionKind.TransferOut, -0.2m, ""),
                ("c3", TransactionKind.Fee, -0.00005m, ""),
            ]),
            "a transfer within the wallet is only its fee");
    }

    [Test]
    public void AnUnconfirmedTransactionWaits()
    {
        var pending = new EsploraTransaction("d4", [new EsploraInput(Output(Other, 2_000))], [Output(OwnA, 1_000)], 1_000, new EsploraStatus(Confirmed: false, BlockTime: null));

        Assert.That(BitcoinBooking.Book([pending], Own), Is.Empty);
    }

    [Test]
    public void TheMovesOfATransactionHaveTheKeysOfItsExportRows()
    {
        var txid = new string('e', 64);
        var receipt = Transaction(txid, [Output(Other, 60_000_000)], [Output(OwnA, 50_000_000)], 10_000_000);
        var spend = Transaction(txid.Replace('e', 'f'), [Output(OwnA, 50_000_000)], [Output(Other, 20_000_000), Output(Change, 29_990_000)], 10_000);
        var export = TrezorExport.Parse(
            string.Join(
                '\n',
                TrezorExport.Header,
                $"{BlockTime},,,RECV,{txid},,,{OwnA},,0.5,BTC,,",
                $"{BlockTime},,,SENT,{txid.Replace('e', 'f')},0.0001,BTC,{Other},,0.2,BTC,,"),
            new DateOnly(2000, 1, 1),
            new DateOnly(2026, 12, 31));

        var chainKeys = BitcoinBooking.Book([receipt, spend], Own).Select(static move => move.DedupeKey);
        var exportKeys = TrezorBooking.Book([export]).Transactions.Select(static transaction => transaction.DedupeKey);

        Assert.That(chainKeys, Is.EquivalentTo(exportKeys), "the chain and the export book a transaction once");
    }

    private static EsploraTransaction Transaction(string txid, EsploraOutput[] inputs, EsploraOutput[] outputs, long fee)
    {
        return new EsploraTransaction(txid, inputs.Select(static output => new EsploraInput(output)).ToArray(), outputs, fee, new EsploraStatus(Confirmed: true, BlockTime));
    }

    private static EsploraOutput Output(string address, long value)
    {
        return new EsploraOutput(value, address);
    }
}
