using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Locks;

internal sealed class PostgresLockHandle(ApplicationDbContext dbContext, int applicationKey, int lockKey) : IAsyncDisposable
{
    public async ValueTask DisposeAsync()
    {
        try
        {
            await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({applicationKey}, {lockKey})", CancellationToken.None);
        }
        finally
        {
            await dbContext.Database.CloseConnectionAsync();
        }
    }
}
