using EvilBrains.EvilStock.Data;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Lock;

internal sealed class PostgresLockHandle(ApplicationDbContext dbContext, int applicationKey, int lockKey) : IAsyncDisposable
{
    private bool disposed;

    public async ValueTask DisposeAsync()
    {
        if (this.disposed)
            return;

        this.disposed = true;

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
