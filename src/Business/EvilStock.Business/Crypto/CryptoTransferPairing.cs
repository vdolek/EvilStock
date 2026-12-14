using System.Text.Json;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Trezor;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Crypto;

/// <summary>
/// The coin transfers of the Revolut and Trezor accounts; a caller holds <see cref="Lock.LockName.CryptoImport"/>.
/// </summary>
internal sealed class CryptoTransferPairing(ApplicationDbContext dbContext)
{
    private static readonly string TransactionIdColumn = TrezorExport.Columns[4];

    /// <summary>
    /// Pairs the unpaired transfers the user did not confirm; answers the pairs made.
    /// </summary>
    public async Task<int> Pair(CancellationToken token)
    {
        // A coin transfer moves one coin; an AnyCoin purchase pays koruna.
        var unpaired = await this.Unpaired()
            .Where(static transaction => !transaction.Confirmed && transaction.Entries.Count == 1 && transaction.Entries.All(static entry => entry.Asset!.Kind == AssetKind.Crypto))
            .OrderBy(static transaction => transaction.Day)
            .ThenBy(static transaction => transaction.Id)
            .Select(static transaction => new UnpairedRow(
                transaction.Id,
                transaction.Kind,
                transaction.Day,
                transaction.Portfolio!.AccountId,
                transaction.Entries.Single().AssetId,
                transaction.Entries.Single().Quantity,
                transaction.RawRecord!.ImportRun!.Source == DataSource.Trezor || transaction.RawRecord.ImportRun.Source == DataSource.Blockchain ? transaction.RawRecord.Content : null))
            .ToListAsync(token);

        var transfers = unpaired.ConvertAll(static row => new CryptoTransfer(row.Id, row.Kind, row.Day, row.AccountId, row.AssetId, Math.Abs(row.Quantity), TransactionId(row.Content)));
        var pairs = CryptoTransfers.Pair(transfers);

        foreach (var pair in pairs)
        {
            await dbContext.Transactions
                .Where(transaction => transaction.Id == pair.TransferInId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static transaction => transaction.TransferOutTransactionId, pair.TransferOutId), token);
        }

        return pairs.Count;
    }

    /// <summary>
    /// The transfers of the coin accounts without their other side.
    /// </summary>
    public IQueryable<Transaction> Unpaired()
    {
        return dbContext.Transactions
            .Where(static transaction => transaction.Portfolio!.Account!.Platform == Platform.Revolut || transaction.Portfolio.Account.Platform == Platform.Trezor)
            .Where(transaction => (transaction.Kind == TransactionKind.TransferIn && transaction.TransferOutTransactionId == null)
                || (transaction.Kind == TransactionKind.TransferOut && !dbContext.Transactions.Any(other => other.TransferOutTransactionId == transaction.Id)));
    }

    /// <summary>
    /// The blockchain transaction of a Trezor export row or of a transaction read from the chain.
    /// </summary>
    internal static string? TransactionId(string? content)
    {
        if (content is null)
            return null;

        using var row = JsonDocument.Parse(content);

        return row.RootElement.TryGetProperty(TransactionIdColumn, out var cell) && cell.ValueKind == JsonValueKind.String ? cell.GetString() : null;
    }

    private sealed record UnpairedRow(Guid Id, TransactionKind Kind, DateOnly Day, Guid AccountId, Guid AssetId, decimal Quantity, string? Content);
}
