using System.Data;
using EvilBrains.EvilStock.Api.Contract.ImportRuns;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.ImportRuns;

internal sealed class ImportRunService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    IPortuTransferPairing pairing,
    ICryptoTransferPairing cryptoPairing,
    IAnyCoinPurchasePairing purchasePairing,
    TimeProvider clock,
    ILogger<ImportRunService> logger) : IImportRunService
{
    /// <summary>
    /// The sources that download on their own.
    /// </summary>
    private static readonly DataSource[] Downloads = [DataSource.Cnb, DataSource.Csu, DataSource.Yahoo, DataSource.Trading212, DataSource.Blockchain];

    private static readonly DataSource[] Uploads = [DataSource.Portu, DataSource.Revolut, DataSource.Trezor, DataSource.AnyCoin];

    /// <summary>
    /// The downloads that bring transactions into an account.
    /// </summary>
    private static readonly DataSource[] AccountDownloads = [DataSource.Trading212, DataSource.Blockchain];

    public async Task<ImportRunPageItem> ListImportRuns(ImportRunQuery query, CancellationToken token)
    {
        // All reads see one state.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);

        var sources = query.Sources;
        var ofSources = dbContext.ImportRuns.Where(run => sources.Count == 0 || sources.Contains(run.Source));
        var unchanged = ofSources.Where(static run =>
            Downloads.Contains(run.Source) && run.Outcome == ImportOutcome.Succeeded && run.NewRows == 0 && run.Deleted == null);
        var listed = query.HideUnchanged
            ? ofSources.Where(run => !unchanged.Select(static hidden => hidden.Id).Contains(run.Id))
            : ofSources;

        var runs = await listed
            .OrderByDescending(static run => run.Started)
            .ThenByDescending(static run => run.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(ImportRunItems.FromRun)
            .ToListAsync(token);

        var total = await listed.CountAsync(token);
        var unchangedCount = await unchanged.CountAsync(token);

        var deletable = await this.DeletableRuns()
            .Select(static run => run.Id)
            .ToListAsync(token);

        return new ImportRunPageItem
        {
            Items = runs.ConvertAll(run => run with { Deletable = deletable.Contains(run.Id) }),
            Total = total,
            Unchanged = unchangedCount,
        };
    }

    public async Task<ImportRunDeletionResult> PreviewImportRunDelete(Guid importRunId, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);

        var accountId = await this.DeletableRuns()
            .Where(run => run.Id == importRunId)
            .Select(static run => run.AccountId)
            .SingleOrDefaultAsync(token);

        if (accountId is null)
            return await this.NotDeletable(importRunId, token);

        var imported = dbContext.Transactions.Where(transaction => transaction.RawRecord!.ImportRunId == importRunId);
        var kept = dbContext.Transactions.Where(transaction => transaction.RawRecordId == null || transaction.RawRecord!.ImportRunId != importRunId);
        var paired = kept.Where(other => imported.Any(given => given.Id == other.TransferOutTransactionId || given.TransferOutTransactionId == other.Id));

        var transactions = await imported.CountAsync(token);

        var emptyPortfolios = await dbContext.Portfolios
            .Where(portfolio => portfolio.AccountId == accountId && !kept.Any(other => other.PortfolioId == portfolio.Id))
            .CountAsync(token);

        // A purchase whose arrival goes is deleted whole.
        var purchases = await paired
            .Where(static other => other.RawRecord!.ImportRun!.Source == DataSource.AnyCoin && other.Kind == TransactionKind.TransferOut)
            .CountAsync(token);

        var unpairedTransfers = await paired.CountAsync(token) - purchases;

        return new ImportRunDeletionItem { Transactions = transactions, EmptyPortfolios = emptyPortfolios, UnpairedTransfers = unpairedTransfers, Purchases = purchases };
    }

    /// <summary>
    /// Takes the locks of a delete, always in this order: transfers pair across accounts.
    /// </summary>
    private async Task LockForDelete(Guid importRunId, CancellationToken token)
    {
        var source = await dbContext.ImportRuns
            .Where(run => run.Id == importRunId)
            .Select(static run => (DataSource?)run.Source)
            .SingleOrDefaultAsync(token);

        // A download that read the known items before the delete would skip the deleted ones for good.
        if (source == DataSource.Trading212)
            await locks.AcquireForTransaction(LockName.Trading212Download, token);

        await locks.AcquireForTransaction(LockName.PortuImport, token);
        await locks.AcquireForTransaction(LockName.CryptoImport, token);
    }

    public async Task<ImportRunDeleteOutcome> DeleteImportRun(Guid importRunId, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        await this.LockForDelete(importRunId, token);

        var accountId = await this.DeletableRuns()
            .Where(run => run.Id == importRunId)
            .Select(static run => run.AccountId)
            .SingleOrDefaultAsync(token);

        if (accountId is null)
            return await this.NotDeletable(importRunId, token);

        var imported = dbContext.Transactions.Where(transaction => transaction.RawRecord!.ImportRunId == importRunId);

        // A pair the user made comes undone with either side.
        await dbContext.Transactions
            .Where(paired => imported.Any(other => other.Id == paired.TransferOutTransactionId))
            .ExecuteUpdateAsync(
                static setters => setters
                    .SetProperty(static paired => paired.TransferOutTransactionId, (Guid?)null)
                    .SetProperty(static paired => paired.Confirmed, valueExpression: false),
                token);

        await dbContext.Transactions
            .Where(given => given.Confirmed && imported.Any(other => other.TransferOutTransactionId == given.Id))
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static given => given.Confirmed, valueExpression: false), token);

        var transactions = await imported.ExecuteDeleteAsync(token);

        await purchasePairing.RemoveWithoutArrival(token);

        // The rows as they came go; the run stays and the list shows it as deleted.
        await dbContext.RawRecords.Where(record => record.ImportRunId == importRunId).ExecuteDeleteAsync(token);

        await dbContext.ImportRuns
            .Where(run => run.Id == importRunId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static run => run.Deleted, clock.GetUtcNow().UtcDateTime), token);

        var portfolios = await this.RemoveLeftovers(accountId.Value, token);

        await pairing.Pair(token);
        await cryptoPairing.Pair(token);
        await purchasePairing.Pair(accountId: null, token);
        await transaction.CommitAsync(token);

        logger.LogInformation(
            "Import run {ImportRunId} was deleted with {Transactions} transactions and {Portfolios} portfolios",
            importRunId,
            transactions,
            portfolios);

        return ImportRunDeleteOutcome.Deleted;
    }

    private async Task<ImportRunDeleteOutcome> NotDeletable(Guid importRunId, CancellationToken token)
    {
        return await dbContext.ImportRuns.AnyAsync(run => run.Id == importRunId, token)
            ? ImportRunDeleteOutcome.NotDeletable
            : ImportRunDeleteOutcome.NotFound;
    }

    /// <summary>
    /// Deletes the account's empty portfolios and answers their number. A download skipped what the upload had booked,
    /// so the next one reads the account's addresses whole again.
    /// </summary>
    private async Task<int> RemoveLeftovers(Guid accountId, CancellationToken token)
    {
        var portfolios = await dbContext.Portfolios
            .Where(portfolio => portfolio.AccountId == accountId && !dbContext.Transactions.Any(other => other.PortfolioId == portfolio.Id))
            .ExecuteDeleteAsync(token);

        await dbContext.WalletAddresses
            .Where(address => address.AccountId == accountId)
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static address => address.Cursor, (string?)null), token);

        return portfolios;
    }

    /// <summary>
    /// The latest upload of each account and source that did not fail, and the latest download that added transactions;
    /// a deleted run does not count. A later download that remembered items not stored hides the one before it.
    /// </summary>
    private IQueryable<ImportRun> DeletableRuns()
    {
        // A download that remembered items it did not store reads them as known, which ends its reading early.
        var counted = dbContext.ImportRuns.Where(run => run.AccountId != null
            && run.Outcome != ImportOutcome.Failed
            && run.Deleted == null
            && (Uploads.Contains(run.Source)
                || (AccountDownloads.Contains(run.Source)
                    && (run.NewRows > 0 || dbContext.RawRecords.Any(record => record.ImportRunId == run.Id && record.UnstoredWarning != null)))));

        return counted.Where(run => !counted.Any(later => later.AccountId == run.AccountId && later.Source == run.Source && later.Sequence > run.Sequence));
    }
}
