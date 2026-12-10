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
    /// Pairs the waiting purchases of every Trezor account with the unpaired arrivals of its coins.
    /// </summary>
    public async Task<AnyCoinPairs> Pair(CancellationToken token)
    {
        var accounts = await this.ListWaiting(token);
        var pairs = new List<AnyCoinPair>();
        var ambiguous = new List<AnyCoinArrival>();

        foreach (var (accountId, purchases) in accounts)
        {
            var arrivals = await this.ListArrivals(accountId, token);
            var paired = AnyCoinPairing.Pair([.. purchases.Values.Select(static purchase => purchase.Purchase)], arrivals);

            foreach (var pair in paired.Pairs)
                await this.Book(purchases[pair.RawRecordId], pair.TransactionId, token);

            pairs.AddRange(paired.Pairs);
            ambiguous.AddRange(paired.Ambiguous);
        }

        dbContext.ChangeTracker.Clear();

        return new AnyCoinPairs(pairs, ambiguous);
    }

    /// <summary>
    /// The purchases of the uploads not taken back that have no transaction, by account and stored row.
    /// </summary>
    public async Task<Dictionary<Guid, Dictionary<Guid, WaitingPurchase>>> ListWaiting(CancellationToken token)
    {
        var records = await dbContext.RawRecords
            .Where(static record => record.ImportRun!.Source == DataSource.AnyCoin && record.ImportRun.Deleted == null && record.SourceKey != null)
            .Where(record => !dbContext.Transactions.Any(transaction => transaction.RawRecordId == record.Id))
            .Select(static record => new { record.Id, record.Line, AccountId = record.ImportRun!.AccountId!.Value, record.Content })
            .ToListAsync(token);

        return records
            .GroupBy(static record => record.AccountId)
            .ToDictionary(
                static account => account.Key,
                static account => account.ToDictionary(
                    static record => record.Id,
                    static record =>
                    {
                        var row = Row(record.Line, record.Content);

                        return new WaitingPurchase(new AnyCoinPurchase(record.Id, row.Coin, row.Day, row.Quantity), row);
                    }));
    }

    private async Task<List<AnyCoinArrival>> ListArrivals(Guid accountId, CancellationToken token)
    {
        // A Trezor transfer moves one coin.
        return await dbContext.Transactions
            .Where(transaction => transaction.Portfolio!.AccountId == accountId
                && transaction.RawRecord!.ImportRun!.Source == DataSource.Trezor
                && transaction.Kind == TransactionKind.TransferIn
                && transaction.TransferOutTransactionId == null
                && !transaction.Confirmed)
            .Select(static transaction => new AnyCoinArrival(
                transaction.Id,
                transaction.Entries.Single().Asset!.Symbol,
                transaction.Day,
                transaction.Entries.Single().Quantity))
            .ToListAsync(token);
    }

    private async Task Book(WaitingPurchase purchase, Guid arrivalId, CancellationToken token)
    {
        var arrival = await dbContext.Transactions
            .Where(transaction => transaction.Id == arrivalId)
            .Select(static transaction => new { transaction.PortfolioId, transaction.Day })
            .SingleAsync(token);

        var deposit = new Transaction
        {
            PortfolioId = arrival.PortfolioId,
            Day = arrival.Day,
            Kind = TransactionKind.Deposit,
            Note = "AnyCoin",
            DedupeKey = $"anycoin/{purchase.Row.Uid}/deposit",
            RawRecordId = purchase.Purchase.RawRecordId,
            Entries = [new Entry { AssetId = Asset.CzkId, Quantity = purchase.Row.Paid }],
        };
        var payment = new Transaction
        {
            PortfolioId = arrival.PortfolioId,
            Day = arrival.Day,
            Kind = TransactionKind.TransferOut,
            Note = "AnyCoin",
            DedupeKey = $"anycoin/{purchase.Row.Uid}/payment",
            RawRecordId = purchase.Purchase.RawRecordId,
            Entries = [new Entry { AssetId = Asset.CzkId, Quantity = -purchase.Row.Paid }],
        };

        dbContext.Transactions.AddRange(deposit, payment);
        await dbContext.SaveChangesAsync(token);

        await dbContext.Transactions
            .Where(transaction => transaction.Id == arrivalId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static transaction => transaction.TransferOutTransactionId, payment.Id), token);
    }

    private static AnyCoinRow Row(int line, string content)
    {
        var columns = JsonSerializer.Deserialize<Dictionary<string, string>>(content)!;

        return AnyCoinExport.Read(line, [.. AnyCoinExport.Columns.Select(column => columns[column])]);
    }
}
