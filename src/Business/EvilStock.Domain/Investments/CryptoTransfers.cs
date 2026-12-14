using EvilBrains.EvilStock.Domain.Portu;

namespace EvilBrains.EvilStock.Domain.Investments;

public static class CryptoTransfers
{
    /// <summary>
    /// The pairs of unpaired coin transfers. A blockchain transaction with one transfer out and one in pairs them where
    /// the coins differ, an exchange, or where the quantities match. A transfer out of one account and a transfer in to
    /// another, not both of a known and different transaction, pair where the coin and the quantity match, the days
    /// differ by one at most and neither has another match.
    /// </summary>
    public static List<TransferPair> Pair(IReadOnlyList<CryptoTransfer> transfers)
    {
        var pairs = new List<TransferPair>();

        foreach (var chain in transfers.Where(static transfer => transfer.TransactionId is not null).GroupBy(static transfer => transfer.TransactionId, StringComparer.Ordinal))
        {
            if (chain.Where(static transfer => transfer.Kind == TransactionKind.TransferOut).ToList() is [var transferOut]
                && chain.Where(static transfer => transfer.Kind == TransactionKind.TransferIn).ToList() is [var transferIn]
                && (transferOut.AssetId != transferIn.AssetId || transferOut.Quantity == transferIn.Quantity))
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
            .ToLookup(static transfer => (transfer.AssetId, transfer.Quantity));
        var outsByCoin = outs.ToLookup(static transfer => (transfer.AssetId, transfer.Quantity));

        foreach (var transferOut in outs)
        {
            var coin = (transferOut.AssetId, transferOut.Quantity);

            if (ins[coin].Where(transferIn => Match(transferOut, transferIn)).Take(2).ToList() is [var transferIn]
                && outsByCoin[coin].Where(other => Match(other, transferIn)).Take(2).Count() == 1)
            {
                pairs.Add(new TransferPair(transferOut.Id, transferIn.Id));
            }
        }

        return pairs;
    }

    private static bool Match(CryptoTransfer transferOut, CryptoTransfer transferIn)
    {
        return transferOut.AccountId != transferIn.AccountId
            && (transferOut.TransactionId is null || transferIn.TransactionId is null || string.Equals(transferOut.TransactionId, transferIn.TransactionId, StringComparison.Ordinal))
            && transferOut.AssetId == transferIn.AssetId
            && transferOut.Quantity == transferIn.Quantity
            && Math.Abs(transferOut.Day.DayNumber - transferIn.Day.DayNumber) <= 1;
    }
}
