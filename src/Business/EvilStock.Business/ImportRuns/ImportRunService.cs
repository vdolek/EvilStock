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
    PortuTransferPairing pairing,
    CryptoTransferPairing cryptoPairing,
    AnyCoinPurchasePairing purchasePairing,
    TimeProvider clock,
    ILogger<ImportRunService> logger) : IImportRunService
{
    /// <summary>
    /// The sources that download on their own.
    /// </summary>
    private static readonly DataSource[] Downloads = [DataSource.Cnb, DataSource.Yahoo, DataSource.Trading212, DataSource.Blockchain];

    private static readonly DataSource[] Uploads = [DataSource.Portu, DataSource.Revolut, DataSource.Trezor, DataSource.AnyCoin];

    public async Task<ImportRunPageItem> ListImportRuns(ImportRunQuery query, CancellationToken token)
    {
        // All reads see one state.
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);

        var sources = query.Sources;
        var ofSources = dbContext.ImportRuns.Where(run => sources.Count == 0 || sources.Contains(run.Source));
        var unchanged = ofSources.Where(static run =>
            Downloads.Contains(run.Source) && run.Outcome == ImportOutcome.Succeeded && run.NewRows == 0 && run.Deleted == null);
        var listed = query.HideUnchanged
            ? ofSources.Where(static run =>
                !(Downloads.Contains(run.Source) && run.Outcome == ImportOutcome.Succeeded && run.NewRows == 0 && run.Deleted == null))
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

    public async Task<ImportRunDeleteOutcome> DeleteImportRun(Guid id, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // Transfers pair across accounts. The locks are always taken in this order.
        await locks.AcquireForTransaction(LockName.PortuImport, token);
        await locks.AcquireForTransaction(LockName.CryptoImport, token);

        var accountId = await this.DeletableRuns()
            .Where(run => run.Id == id)
            .Select(static run => run.AccountId)
            .SingleOrDefaultAsync(token);

        if (accountId is null)
        {
            return await dbContext.ImportRuns.AnyAsync(run => run.Id == id, token)
                ? ImportRunDeleteOutcome.NotDeletable
                : ImportRunDeleteOutcome.NotFound;
        }

        var imported = dbContext.Transactions.Where(transaction => transaction.RawRecord!.ImportRunId == id);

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

        // The run and its rows as they came stay; the list shows the run as deleted.
        await dbContext.ImportRuns
            .Where(run => run.Id == id)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static run => run.Deleted, clock.GetUtcNow().UtcDateTime), token);

        var portfolios = await this.RemoveLeftovers(accountId.Value, token);

        await pairing.Pair(token);
        await cryptoPairing.Pair(token);
        await purchasePairing.Pair(accountId: null, token);
        await transaction.CommitAsync(token);

        logger.LogInformation(
            "Import run {ImportRunId} was deleted with {Transactions} transactions and {Portfolios} portfolios",
            id,
            transactions,
            portfolios);

        return ImportRunDeleteOutcome.Deleted;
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
    /// The latest successful upload of each account that is not deleted.
    /// </summary>
    private IQueryable<ImportRun> DeletableRuns()
    {
        return dbContext.ImportRuns
            .Where(static run => Uploads.Contains(run.Source) && run.AccountId != null && run.Outcome != ImportOutcome.Failed && run.Deleted == null)
            .Where(run => !dbContext.ImportRuns.Any(later => later.AccountId == run.AccountId
                && later.Source == run.Source
                && later.Outcome != ImportOutcome.Failed
                && later.Deleted == null
                && later.Sequence > run.Sequence));
    }
}
