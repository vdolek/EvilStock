using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Portu;

public static class PortuTransfers
{
    /// <summary>
    /// Pairs a transfer out with a transfer in of the same day, asset and opposite quantity whose portfolios name each
    /// other, in the order given. A transfer of other than one asset stays unpaired.
    /// </summary>
    public static List<TransferPair> Pair(IReadOnlyList<PortuTransfer> transfers)
    {
        var single = transfers
            .Where(static transfer => transfer.Entries.Count == 1)
            .ToList();

        // An in is found by its day, asset, quantity and the two portfolios.
        var ins = single
            .Where(static transfer => transfer.Kind == TransactionKind.TransferIn)
            .GroupBy(static transfer => (transfer.Day, transfer.Entries[0].AssetId, transfer.Entries[0].Quantity, From: PortuCsv.CounterpartyOrDefault(transfer.Note ?? ""), To: transfer.Portfolio))
            .ToDictionary(static group => group.Key, static group => new Queue<Guid>(group.Select(static transfer => transfer.Id)));
        var pairs = new List<TransferPair>();

        foreach (var transferOut in single.Where(static transfer => transfer.Kind == TransactionKind.TransferOut))
        {
            var entry = transferOut.Entries[0];
            var key = (transferOut.Day, entry.AssetId, -entry.Quantity, From: (string?)transferOut.Portfolio, To: PortuCsv.CounterpartyOrDefault(transferOut.Note ?? "") ?? "");

            if (ins.TryGetValue(key, out var candidates) && candidates.TryDequeue(out var transferInId))
                pairs.Add(new TransferPair(transferOut.Id, transferInId));
        }

        return pairs;
    }
}
