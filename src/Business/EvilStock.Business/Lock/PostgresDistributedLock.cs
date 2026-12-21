using System.Buffers.Binary;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Lock;

/// <summary>
/// A PostgreSQL advisory lock keyed by the <see cref="LockName"/> and by the application, or by the current user for a
/// lock over a user's data.
/// </summary>
internal sealed class PostgresDistributedLock(ApplicationDbContext dbContext, IUserContext userContext) : IDistributedLock
{
    // "EvSt"
    private const int ApplicationKey = 0x45765374;

    private static readonly LockName[] Shared = [LockName.UserSeed, LockName.PriceDownload];

    public async Task<IHeldLock?> TryAcquire(LockName name, CancellationToken token)
    {
        // A session lock belongs to its connection, which stays open until the handle is disposed.
        await dbContext.Database.OpenConnectionAsync(token);

        var locked = false;

        try
        {
            // Not cancelled between taking the lock and reading the answer, so a taken lock always gets its handle.
            var space = this.Space(name);

            locked = await dbContext.Database
                .SqlQuery<bool>($"SELECT pg_try_advisory_lock({space}, {(int)name}) AS \"Value\"")
                .SingleAsync(CancellationToken.None);

            return locked ? new PostgresLockHandle(dbContext, space, (int)name) : null;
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

        var space = this.Space(name);

        await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({space}, {(int)name})", token);
    }

    /// <summary>
    /// The first key: the application's for a shared lock, one of the user's for a lock over their data, so users do
    /// not wait for each other.
    /// </summary>
    private int Space(LockName name)
    {
        if (Shared.Contains(name))
            return ApplicationKey;

        var bytes = userContext.UserId.ToByteArray();
        var space = 0;

        for (var offset = 0; offset < bytes.Length; offset += sizeof(int))
            space ^= BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset));

        return space;
    }
}
