using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EvilBrains.EvilStock.Business.ImportRuns;

/// <summary>
/// The steps every upload of a file into an account takes around its own parsing and booking.
/// </summary>
internal static class AccountUploads
{
    public static async Task<UploadAccount> Check(ApplicationDbContext dbContext, Guid accountId, Platform platform, CancellationToken token)
    {
        var found = await dbContext.Accounts
            .Where(account => account.Id == accountId)
            .Select(static account => (Platform?)account.Platform)
            .SingleOrDefaultAsync(token);

        if (found is null)
            return UploadAccount.NotFound;

        return found == platform ? UploadAccount.Found : UploadAccount.OtherPlatform;
    }

    /// <summary>
    /// Opens the upload's transaction and takes its lock; <see langword="null"/> when a delete of the account finished
    /// while the upload waited.
    /// </summary>
    public static async Task<IDbContextTransaction?> BeginLocked(ApplicationDbContext dbContext, IDistributedLock locks, LockName lockName, Guid accountId, CancellationToken token)
    {
        var transaction = await dbContext.Database.BeginTransactionAsync(token);

        try
        {
            await locks.AcquireForTransaction(lockName, token);

            if (await dbContext.Accounts.AnyAsync(account => account.Id == accountId, token))
                return transaction;
        }
        catch
        {
            await transaction.DisposeAsync();
            throw;
        }

        await transaction.DisposeAsync();

        return null;
    }
}
