using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.ImportRuns;

internal static class AccountDataDays
{
    /// <summary>
    /// The Prague day of each account's last upload or download that brought its transactions.
    /// </summary>
    public static async Task<Dictionary<Guid, DateOnly>> ListByAccount(ApplicationDbContext dbContext, CancellationToken token)
    {
        // A run that failed brought nothing; a deleted one has nothing left; AnyCoin brings no transaction of the wallet.
        var uploads = await dbContext.ImportRuns
            .Where(static run => run.AccountId != null && run.Outcome != ImportOutcome.Failed && run.Deleted == null && run.Source != DataSource.AnyCoin)
            .GroupBy(static run => run.AccountId!.Value)
            .Select(static group => new AccountUpload(group.Key, group.Max(static run => run.Finished)))
            .ToListAsync(token);

        return uploads.ToDictionary(static upload => upload.AccountId, static upload => PragueCalendar.Day(new DateTimeOffset(upload.Finished, TimeSpan.Zero)));
    }

    private sealed record AccountUpload(Guid AccountId, DateTime Finished);
}
