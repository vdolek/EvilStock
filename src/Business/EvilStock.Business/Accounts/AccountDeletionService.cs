using System.Data;
using EvilBrains.EvilStock.Api.Contract.Accounts;
using EvilBrains.EvilStock.Business.AnyCoin;
using EvilBrains.EvilStock.Business.Crypto;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EvilBrains.EvilStock.Business.Accounts;

internal sealed class AccountDeletionService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    IPortuTransferPairing pairing,
    ICryptoTransferPairing cryptoPairing,
    IAnyCoinPurchasePairing purchasePairing,
    ILogger<AccountDeletionService> logger) : IAccountDeletionService
{
    public async Task<AccountDeletionResult> PreviewAccountDelete(Guid accountId, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);

        if (!await dbContext.Accounts.AnyAsync(account => account.Id == accountId, token))
            return AccountFailure.NotFound;

        var owned = this.Owned(accountId);
        var paired = dbContext.Transactions
            .Where(other => other.Portfolio!.AccountId != accountId)
            .Where(other => owned.Any(given => given.Id == other.TransferOutTransactionId || given.TransferOutTransactionId == other.Id));

        // A purchase whose arrival goes is deleted whole.
        var purchases = await paired
            .Where(static other => other.RawRecord!.ImportRun!.Source == DataSource.AnyCoin && other.Kind == TransactionKind.TransferOut)
            .CountAsync(token);

        return new AccountDeletionItem
        {
            Portfolios = await dbContext.Portfolios.CountAsync(portfolio => portfolio.AccountId == accountId, token),
            Transactions = await owned.CountAsync(token),
            ImportRuns = await dbContext.ImportRuns.CountAsync(run => run.AccountId == accountId, token),
            WalletAddresses = await dbContext.WalletAddresses.CountAsync(address => address.AccountId == accountId, token),
            UnpairedTransfers = await paired.CountAsync(token) - purchases,
            Purchases = purchases,
        };
    }

    public async Task<AccountFailure?> DeleteAccount(Guid accountId, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        var platform = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .Select(static account => (Platform?)account.Platform)
            .SingleOrDefaultAsync(token);

        if (platform is null)
            return AccountFailure.NotFound;

        await this.LockForDelete(platform.Value, token);

        var owned = this.Owned(accountId);

        // A pair the user made comes undone with either side.
        await dbContext.Transactions
            .Where(paired => owned.Any(other => other.Id == paired.TransferOutTransactionId))
            .ExecuteUpdateAsync(
                static setters => setters
                    .SetProperty(static paired => paired.TransferOutTransactionId, (Guid?)null)
                    .SetProperty(static paired => paired.Confirmed, valueExpression: false),
                token);

        await dbContext.Transactions
            .Where(given => given.Confirmed && owned.Any(other => other.TransferOutTransactionId == given.Id))
            .ExecuteUpdateAsync(static setters => setters.SetProperty(static given => given.Confirmed, valueExpression: false), token);

        var transactions = await owned.ExecuteDeleteAsync(token);

        await purchasePairing.RemoveWithoutArrival(token);

        // The runs and their rows go first; their account is not their cascade.
        var runs = await dbContext.ImportRuns
            .Where(run => run.AccountId == accountId)
            .ExecuteDeleteAsync(token);

        // Portfolios, their tags, addresses and share taxation follow the account.
        var deleted = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .ExecuteDeleteAsync(token);

        if (deleted == 0)
            return AccountFailure.NotFound;

        await pairing.Pair(token);
        await cryptoPairing.Pair(token);
        await purchasePairing.Pair(accountId: null, token);
        await transaction.CommitAsync(token);

        logger.LogInformation(
            "Account {AccountId} was deleted with {Transactions} transactions and {ImportRuns} import runs",
            accountId,
            transactions,
            runs);

        return null;
    }

    private IQueryable<Transaction> Owned(Guid accountId)
    {
        return dbContext.Transactions.Where(transaction => transaction.Portfolio!.AccountId == accountId);
    }

    /// <summary>
    /// Takes the locks of a delete, always in this order: a download holds its own lock before the import lock.
    /// </summary>
    private async Task LockForDelete(Platform platform, CancellationToken token)
    {
        // A download that read the known items before the delete would write into the deleted account.
        if (platform == Platform.Trading212)
            await locks.AcquireForTransaction(LockName.Trading212Download, token);

        if (platform == Platform.Trezor)
            await locks.AcquireForTransaction(LockName.WalletDownload, token);

        if (platform == Platform.EmployeeShares)
            await locks.AcquireForTransaction(LockName.ShareEntry, token);

        await locks.AcquireForTransaction(LockName.PortuImport, token);
        await locks.AcquireForTransaction(LockName.CryptoImport, token);
    }
}
