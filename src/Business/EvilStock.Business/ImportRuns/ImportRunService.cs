using EvilBrains.EvilStock.Api.Contract.ImportRuns;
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
    ILogger<ImportRunService> logger) : IImportRunService
{
    private const int Count = 20;

    public async Task<IReadOnlyList<ImportRunItem>> ListImportRuns(CancellationToken token)
    {
        var runs = await dbContext.ImportRuns
            .OrderByDescending(static run => run.Started)
            .ThenByDescending(static run => run.Id)
            .Take(Count)
            .Select(ImportRunItems.FromRun)
            .ToListAsync(token);

        var deletable = await this.DeletableRuns()
            .Select(static run => run.Id)
            .ToListAsync(token);

        return runs.ConvertAll(run => run with { Deletable = deletable.Contains(run.Id) });
    }

    public async Task<ImportRunDeleteOutcome> DeleteImportRun(Guid id, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // Only Portu files are uploaded; their transfers pair across accounts.
        await locks.AcquireForTransaction(LockName.PortuImport, token);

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

        await dbContext.Transactions
            .Where(paired => imported.Any(other => other.Id == paired.TransferOutTransactionId))
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static paired => paired.TransferOutTransactionId, (Guid?)null), token);

        var transactions = await imported.ExecuteDeleteAsync(token);

        await dbContext.ImportRuns
            .Where(run => run.Id == id)
            .ExecuteDeleteAsync(token);

        var portfolios = await dbContext.Portfolios
            .Where(portfolio => portfolio.AccountId == accountId && !dbContext.Transactions.Any(other => other.PortfolioId == portfolio.Id))
            .ExecuteDeleteAsync(token);

        // Funds first: a currency left without entries can still quote one; its prices go with it.
        var assets = await this.UnusedAssets()
            .Where(static asset => asset.Kind != AssetKind.Currency)
            .ExecuteDeleteAsync(token);

        assets += await this.UnusedAssets().ExecuteDeleteAsync(token);

        await pairing.Pair(token);
        await transaction.CommitAsync(token);

        logger.LogInformation(
            "Import run {ImportRunId} was deleted with {Transactions} transactions, {Portfolios} portfolios and {Assets} assets",
            id,
            transactions,
            portfolios,
            assets);

        return ImportRunDeleteOutcome.Deleted;
    }

    /// <summary>
    /// The latest successful upload of each account.
    /// </summary>
    private IQueryable<ImportRun> DeletableRuns()
    {
        return dbContext.ImportRuns
            .Where(static run => run.AccountId != null && run.Outcome != ImportOutcome.Failed)
            .Where(run => !dbContext.ImportRuns.Any(later => later.AccountId == run.AccountId && later.Outcome != ImportOutcome.Failed && later.Started > run.Started));
    }

    private IQueryable<Asset> UnusedAssets()
    {
        return dbContext.Assets
            .Where(static asset => asset.Id != Asset.CzkId && asset.Id != Asset.EurId && asset.Id != Asset.UsdId)
            .Where(asset => !dbContext.Entries.Any(entry => entry.AssetId == asset.Id))
            .Where(asset => !dbContext.Assets.Any(quoted => quoted.QuoteAssetId == asset.Id));
    }
}
