using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;

namespace EvilBrains.EvilStock.Tests.Trezor;

public class CryptoTransfersTests
{
    private static readonly Guid Revolut = Guid.CreateVersion7();

    private static readonly Guid Trezor = Guid.CreateVersion7();

    private static readonly Guid Btc = Guid.CreateVersion7();

    private static readonly Guid Eth = Guid.CreateVersion7();

    [Test]
    public void OneTransferOutAndOneInOfATransactionPairAlsoForDifferentCoins()
    {
        var transferOut = Transfer(TransactionKind.TransferOut, Trezor, Btc, 1, "2026-01-05", "tx1");
        var transferIn = Transfer(TransactionKind.TransferIn, Trezor, Eth, 30, "2026-01-05", "tx1");

        Assert.That(CryptoTransfers.Pair([transferOut, transferIn]), Is.EqualTo([new TransferPair(transferOut.Id, transferIn.Id)]));
    }

    [TestCase("2026-01-04", "1", true)]
    [TestCase("2026-01-06", "1", true)]
    [TestCase("2026-01-07", "1", false)]
    [TestCase("2026-01-05", "0.99", false)]
    public void TransfersOfTwoAccountsPairByCoinQuantityAndDay(string inDay, decimal quantity, bool paired)
    {
        var transferOut = Transfer(TransactionKind.TransferOut, Revolut, Btc, 1, "2026-01-05", transactionId: null);
        var transferIn = Transfer(TransactionKind.TransferIn, Trezor, Btc, quantity, inDay, "tx1");

        Assert.That(CryptoTransfers.Pair([transferOut, transferIn]), Has.Count.EqualTo(paired ? 1 : 0));
    }

    [Test]
    public void ATransferWithTwoMatchesStaysUnpaired()
    {
        var transferOut = Transfer(TransactionKind.TransferOut, Revolut, Btc, 1, "2026-01-05", transactionId: null);
        var otherOut = Transfer(TransactionKind.TransferOut, Revolut, Btc, 1, "2026-01-06", transactionId: null);
        var transferIn = Transfer(TransactionKind.TransferIn, Trezor, Btc, 1, "2026-01-05", "tx1");

        Assert.That(CryptoTransfers.Pair([transferOut, otherOut, transferIn]), Is.Empty);
    }

    [Test]
    public void TransfersOfOneTransactionAndCoinWithDifferentQuantitiesStayUnpaired()
    {
        var transferOut = Transfer(TransactionKind.TransferOut, Trezor, Btc, 1.5m, "2026-01-05", "tx1");
        var transferIn = Transfer(TransactionKind.TransferIn, Revolut, Btc, 0.5m, "2026-01-05", "tx1");

        Assert.That(CryptoTransfers.Pair([transferOut, transferIn]), Is.Empty);
    }

    [Test]
    public void TransfersOfTwoKnownTransactionsNeverPair()
    {
        var transferOut = Transfer(TransactionKind.TransferOut, Revolut, Btc, 1, "2026-01-05", "tx1");
        var transferIn = Transfer(TransactionKind.TransferIn, Trezor, Btc, 1, "2026-01-05", "tx2");

        Assert.That(CryptoTransfers.Pair([transferOut, transferIn]), Is.Empty);
    }

    [Test]
    public void TransfersOfOneAccountPairOnlyByTheirTransaction()
    {
        var transferOut = Transfer(TransactionKind.TransferOut, Trezor, Btc, 1, "2026-01-05", "tx1");
        var transferIn = Transfer(TransactionKind.TransferIn, Trezor, Btc, 1, "2026-01-05", "tx2");

        Assert.That(CryptoTransfers.Pair([transferOut, transferIn]), Is.Empty);
    }

    private static CryptoTransfer Transfer(TransactionKind kind, Guid accountId, Guid assetId, decimal quantity, string day, string? transactionId)
    {
        return new CryptoTransfer(Guid.CreateVersion7(), kind, DateOnly.Parse(day, CultureInfo.InvariantCulture), accountId, assetId, quantity, transactionId);
    }
}
