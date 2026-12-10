using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Portu;

/// <summary>
/// The transfers between Portu portfolios; a caller holds <see cref="Lock.LockName.PortuImport"/>.
/// </summary>
internal sealed class PortuTransferPairing(ApplicationDbContext dbContext)
{
    /// <summary>
    /// Pairs the transfers of every Portu account the user did not confirm; answers the pairs made.
    /// </summary>
    public async Task<int> Pair(CancellationToken token)
    {
        var transfers = await this.Unpaired()
            .Where(static transaction => !transaction.Confirmed)
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new PortuTransfer(
                transaction.Id,
                transaction.Kind,
                transaction.Day,
                transaction.Portfolio!.Name,
                transaction.Note,
                transaction.Entries
                    .Select(static entry => new HistoryEntry(entry.AssetId, entry.Quantity))
                    .ToList()))
            .ToListAsync(token);

        var pairs = PortuTransfers.Pair(transfers);

        foreach (var pair in pairs)
        {
            await dbContext.Transactions
                .Where(transaction => transaction.Id == pair.TransferInId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static transaction => transaction.TransferOutTransactionId, pair.TransferOutId), token);
        }

        return pairs.Count;
    }

    public IQueryable<Transaction> Unpaired()
    {
        return dbContext.Transactions
            .Where(static transaction => transaction.Portfolio!.Account!.Platform == Platform.Portu)
            .Where(transaction => (transaction.Kind == TransactionKind.TransferIn && transaction.TransferOutTransactionId == null)
                || (transaction.Kind == TransactionKind.TransferOut && !dbContext.Transactions.Any(other => other.TransferOutTransactionId == transaction.Id)));
    }
}
