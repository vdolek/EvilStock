using EvilBrains.EvilStock.Domain.Portu;

namespace EvilBrains.EvilStock.Domain.Investments;

public static class CryptoTransfers
{
    /// <summary>
    /// The pairs of unpaired coin transfers. A blockchain transaction with one transfer out and one in pairs them, an
    /// exchange where the coins differ. A transfer out of one account and a transfer in to another pair where the coin
    /// and the quantity match, the days differ by one at most and neither has another match.
    /// </summary>
    public static List<TransferPair> Pair(IReadOnlyList<CryptoTransfer> transfers)
    {
        var pairs = new List<TransferPair>();

        foreach (var chain in transfers.Where(static transfer => transfer.TransactionId is not null).GroupBy(static transfer => transfer.TransactionId, StringComparer.Ordinal))
        {
            if (chain.Where(static transfer => transfer.Kind == TransactionKind.TransferOut).ToList() is [var transferOut]
                && chain.Where(static transfer => transfer.Kind == TransactionKind.TransferIn).ToList() is [var transferIn])
            {
                pairs.Add(new TransferPair(transferOut.Id, transferIn.Id));
            }
        }

        var paired = pairs
            .SelectMany(static pair => new[] { pair.TransferOutId, pair.TransferInId })
            .ToHashSet();
        var outs = transfers
            .Where(transfer => transfer.Kind == TransactionKind.TransferOut && !paired.Contains(transfer.Id))
            .ToList();
        var ins = transfers
            .Where(transfer => transfer.Kind == TransactionKind.TransferIn && !paired.Contains(transfer.Id))
            .ToList();

        foreach (var transferOut in outs)
        {
            if (ins.FindAll(transferIn => Match(transferOut, transferIn)) is [var transferIn] && outs.FindAll(other => Match(other, transferIn)).Count == 1)
                pairs.Add(new TransferPair(transferOut.Id, transferIn.Id));
        }

        return pairs;
    }

    private static bool Match(CryptoTransfer transferOut, CryptoTransfer transferIn)
    {
        return transferOut.AccountId != transferIn.AccountId
            && transferOut.AssetId == transferIn.AssetId
            && transferOut.Quantity == transferIn.Quantity
            && Math.Abs(transferOut.Day.DayNumber - transferIn.Day.DayNumber) <= 1;
    }
}
