using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;

namespace EvilBrains.EvilStock.Tests.Portu;

public class PortuTransfersTests
{
    private static readonly Guid Fund = Guid.CreateVersion7();

    private static readonly DateOnly Monday = new(2026, 1, 5);

    [Test]
    public void AnOutPairsWithTheInOfTheSameDayAssetAndQuantityThatNamesIt()
    {
        var transferOut = Transfer(TransactionKind.TransferOut, "Main", "Převod do Other – ABC GY – 2 kusy", -2);
        var transferIn = Transfer(TransactionKind.TransferIn, "Other", "Převod z Main – ABC GY – 2 kusy", 2);

        var pairs = PortuTransfers.Pair(
        [
            transferOut,
            transferIn,
            Transfer(TransactionKind.TransferIn, "Third", "Převod z Main – ABC GY – 2 kusy", 2),
            Transfer(TransactionKind.TransferIn, "Other", "Převod z Main – ABC GY – 3 kusy", 3),
            Transfer(TransactionKind.TransferIn, "Other", "Převod z Main – ABC GY – 2 kusy", 2) with { Day = Monday.AddDays(1) },
        ]);

        Assert.That(pairs, Is.EqualTo([new TransferPair(transferOut.Id, transferIn.Id)]), "another portfolio, quantity or day is no pair");
    }

    [Test]
    public void ATransferOfMoreThanOneAssetStaysUnpaired()
    {
        var transferOut = Transfer(TransactionKind.TransferOut, "Main", "Převod do Other", -2) with { Entries = [new HistoryEntry(Fund, -2), new HistoryEntry(Guid.CreateVersion7(), -1)] };

        var pairs = PortuTransfers.Pair([transferOut, Transfer(TransactionKind.TransferIn, "Other", "Převod z Main", 2)]);

        Assert.That(pairs, Is.Empty);
    }

    private static PortuTransfer Transfer(TransactionKind kind, string portfolio, string note, decimal quantity)
    {
        return new PortuTransfer(Guid.CreateVersion7(), kind, Monday, portfolio, note, [new HistoryEntry(Fund, quantity)]);
    }
}
