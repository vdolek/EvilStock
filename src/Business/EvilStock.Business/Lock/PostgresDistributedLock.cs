using EvilBrains.EvilStock.Data;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Lock;

/// <summary>
/// A PostgreSQL advisory lock keyed by the application and the <see cref="LockName"/>.
/// </summary>
internal sealed class PostgresDistributedLock(ApplicationDbContext dbContext) : IDistributedLock
{
    // "EvSt"
    private const int ApplicationKey = 0x45765374;

    public async Task<IHeldLock?> TryAcquire(LockName name, CancellationToken token)
    {
        // A session lock belongs to its connection, which stays open until the handle is disposed.
        await dbContext.Database.OpenConnectionAsync(token);

        var locked = false;

        try
        {
            // Not cancelled between taking the lock and reading the answer, so a taken lock always gets its handle.
            locked = await dbContext.Database
                .SqlQuery<bool>($"SELECT pg_try_advisory_lock({ApplicationKey}, {(int)name}) AS \"Value\"")
                .SingleAsync(CancellationToken.None);

            return locked ? new PostgresLockHandle(dbContext, ApplicationKey, (int)name) : null;
        }
        finally
        {
            if (!locked)
                await dbContext.Database.CloseConnectionAsync();
        }
    }

    public async Task AcquireForTransaction(LockName name, CancellationToken token)
    {
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A transaction lock needs a transaction.");

        await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({ApplicationKey}, {(int)name})", token);
    }
}
