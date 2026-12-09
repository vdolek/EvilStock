using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Data.Locks;

/// <summary>
/// A PostgreSQL advisory lock keyed by the application and the <see cref="LockName"/>.
/// </summary>
internal sealed class PostgresDistributedLock(ApplicationDbContext dbContext) : IDistributedLock
{
    // "EvSt"
    private const int ApplicationKey = 0x45765374;

    public async Task<IAsyncDisposable?> TryAcquire(LockName name, CancellationToken token)
    {
        // A session lock belongs to its connection, which stays open until the handle is disposed.
        await dbContext.Database.OpenConnectionAsync(token);

        var locked = await dbContext.Database
            .SqlQuery<bool>($"SELECT pg_try_advisory_lock({ApplicationKey}, {(int)name}) AS \"Value\"")
            .SingleAsync(token);

        if (locked)
            return new PostgresLockHandle(dbContext, ApplicationKey, (int)name);

        await dbContext.Database.CloseConnectionAsync();

        return null;
    }

    public async Task AcquireForTransaction(LockName name, CancellationToken token)
    {
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A transaction lock needs a transaction.");

        await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({ApplicationKey}, {(int)name})", token);
    }
}
