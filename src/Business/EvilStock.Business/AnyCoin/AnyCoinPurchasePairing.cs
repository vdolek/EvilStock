using System.Text.Json;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.AnyCoin;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.AnyCoin;

/// <summary>
/// The AnyCoin purchases of the Trezor accounts and their arrivals; a caller holds <see cref="Lock.LockName.CryptoImport"/>.
/// A paired purchase is a deposit of the paid koruna and its transfer out, which the arrival pairs with as an exchange,
/// both on the arrival's day in its portfolio and both of the purchase's stored row.
/// </summary>
internal sealed class AnyCoinPurchasePairing(ApplicationDbContext dbContext)
{
    /// <summary>
    /// Removes the deposits and payments of purchases whose arrival is gone, so they wait again.
    /// </summary>
    public async Task RemoveWithoutArrival(CancellationToken token)
    {
        var orphans = dbContext.Transactions
            .Where(static transaction => transaction.RawRecord!.ImportRun!.Source == DataSource.AnyCoin && transaction.Kind == TransactionKind.TransferOut)
            .Where(transaction => !dbContext.Transactions.Any(other => other.TransferOutTransactionId == transaction.Id))
            .Select(static transaction => transaction.RawRecordId);

        await dbContext.Transactions
            .Where(transaction => orphans.Contains(transaction.RawRecordId))
            .ExecuteDeleteAsync(token);
    }

    /// <summary>
    /// Pairs the waiting purchases of a Trezor account, or of every one, with the unpaired arrivals of its coins.
    /// </summary>
    public async Task<AnyCoinPairs> Pair(Guid? accountId, CancellationToken token)
    {
        var accounts = await this.ListWaiting(accountId, token);
        var pairs = new List<AnyCoinPair>();
        var ambiguous = new List<AnyCoinArrival>();

        foreach (var (account, purchases) in accounts)
        {
            var arrivals = await this.ListArrivals(account, token);
            var paired = AnyCoinPairing.Pair(purchases.Values.Select(static purchase => purchase.Purchase).ToArray(), arrivals.Values.Select(static arrival => arrival.Arrival).ToArray());

            foreach (var pair in paired.Pairs)
                this.Book(purchases[pair.RawRecordId], arrivals[pair.TransactionId]);

            pairs.AddRange(paired.Pairs);
            ambiguous.AddRange(paired.Ambiguous);
        }

        await dbContext.SaveChangesAsync(token);
        dbContext.ChangeTracker.Clear();

        return new AnyCoinPairs(pairs, ambiguous);
    }

    /// <summary>
    /// The purchases of the uploads not taken back that have no transaction, of an account or of every one, by account
    /// and stored row. A row the import no longer understands waits for nothing.
    /// </summary>
    public async Task<Dictionary<Guid, Dictionary<Guid, WaitingPurchase>>> ListWaiting(Guid? accountId, CancellationToken token)
    {
        var records = await dbContext.RawRecords
            .Where(static record => record.ImportRun!.Source == DataSource.AnyCoin && record.ImportRun.Deleted == null && record.SourceKey != null)
            .Where(record => accountId == null || record.ImportRun!.AccountId == accountId)
            .Where(record => !dbContext.Transactions.Any(transaction => transaction.RawRecordId == record.Id))
            .Select(static record => new { record.Id, record.Line, AccountId = record.ImportRun!.AccountId!.Value, record.Content })
            .ToListAsync(token);

        var waiting = new Dictionary<Guid, Dictionary<Guid, WaitingPurchase>>();

        foreach (var record in records)
        {
            if (RowOrDefault(record.Line, record.Content) is not { } row)
                continue;

            var purchases = waiting.TryGetValue(record.AccountId, out var existing) ? existing : waiting[record.AccountId] = [];

            purchases[record.Id] = new WaitingPurchase(new AnyCoinPurchase(record.Id, row.Coin, row.Day, row.Quantity), row);
        }

        return waiting;
    }

    private async Task<Dictionary<Guid, WaitingArrival>> ListArrivals(Guid accountId, CancellationToken token)
    {
        // A Trezor transfer, uploaded or downloaded, moves one coin.
        return await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId
                && (transaction.RawRecord!.ImportRun!.Source == DataSource.Trezor || transaction.RawRecord.ImportRun.Source == DataSource.Blockchain)
                && transaction.Kind == TransactionKind.TransferIn
                && transaction.TransferOutTransactionId == null
                && !transaction.Confirmed)
            .Select(static transaction => new WaitingArrival(
                transaction.PortfolioId,
                new AnyCoinArrival(transaction.Id, transaction.Entries.Single().Asset!.Symbol, transaction.Day, transaction.Entries.Single().Quantity)))
            .ToDictionaryAsync(static arrival => arrival.Arrival.TransactionId, token);
    }

    /// <summary>
    /// Adds the deposit and the payment of a purchase and pairs the arrival with the payment.
    /// </summary>
    private void Book(WaitingPurchase purchase, WaitingArrival arrival)
    {
        var payment = new Transaction
        {
            Id = Guid.CreateVersion7(),
            PortfolioId = arrival.PortfolioId,
            Day = arrival.Arrival.Day,
            Kind = TransactionKind.TransferOut,
            Note = "AnyCoin",
            DedupeKey = $"anycoin/{purchase.Row.Uid}/payment",
            RawRecordId = purchase.Purchase.RawRecordId,
            Entries = [new Entry { AssetId = Asset.CzkId, Quantity = -purchase.Row.Paid }],
        };

        dbContext.Transactions.Add(new Transaction
        {
            PortfolioId = arrival.PortfolioId,
            Day = arrival.Arrival.Day,
            Kind = TransactionKind.Deposit,
            Note = "AnyCoin",
            DedupeKey = $"anycoin/{purchase.Row.Uid}/deposit",
            RawRecordId = purchase.Purchase.RawRecordId,
            Entries = [new Entry { AssetId = Asset.CzkId, Quantity = purchase.Row.Paid }],
        });
        dbContext.Transactions.Add(payment);

        var paired = new Transaction { Id = arrival.Arrival.TransactionId, TransferOutTransactionId = payment.Id };

        dbContext.Transactions.Attach(paired).Property(static transaction => transaction.TransferOutTransactionId).IsModified = true;
    }

    private static AnyCoinRow? RowOrDefault(int line, string content)
    {
        var columns = JsonSerializer.Deserialize<Dictionary<string, string>>(content)!;

        try
        {
            return AnyCoinExport.Read(line, AnyCoinExport.Columns.Select(column => columns.GetValueOrDefault(column, "")).ToArray());
        }
        catch (AnyCoinFormatException)
        {
            return null;
        }
    }

    private sealed record WaitingArrival(Guid PortfolioId, AnyCoinArrival Arrival);
}
