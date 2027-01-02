using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Lock;

/// <summary>
/// A PostgreSQL advisory lock keyed by the <see cref="LockName"/> and by the application, or by the current user for a
/// download, which reads only that user's sources.
/// </summary>
internal sealed class PostgresDistributedLock(ApplicationDbContext dbContext, IUserContext userContext) : IDistributedLock
{
    // "EvSt"
    private const int ApplicationKey = 0x45765374;

    private static readonly LockName[] PerUser = [LockName.Trading212Download, LockName.WalletDownload];

    public async Task<IHeldLock?> TryAcquire(LockName name, CancellationToken token)
    {
        // A session lock belongs to its connection, which stays open until the handle is disposed.
        await dbContext.Database.OpenConnectionAsync(token);

        var locked = false;

        try
        {
            // Not cancelled between taking the lock and reading the answer, so a taken lock always gets its handle.
            var space = this.Space(name);
            var key = Key(name);

            locked = await dbContext.Database
                .SqlQuery<bool>($"SELECT pg_try_advisory_lock({space}, {key}) AS \"Value\"")
                .SingleAsync(CancellationToken.None);

            return locked ? new PostgresLockHandle(dbContext, space, key) : null;
        }
        finally
        {
            if (!locked)
                await dbContext.Database.CloseConnectionAsync();
        }
    }

    public async Task<bool> TryAcquireForTransaction(LockName name, CancellationToken token)
    {
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A transaction lock needs a transaction.");

        var space = this.Space(name);
        var key = Key(name);

        return await dbContext.Database
            .SqlQuery<bool>($"SELECT pg_try_advisory_xact_lock({space}, {key}) AS \"Value\"")
            .SingleAsync(token);
    }

    public async Task AcquireForTransaction(LockName name, CancellationToken token)
    {
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A transaction lock needs a transaction.");

        var space = this.Space(name);

        await dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({space}, {Key(name)})", token);
    }

    /// <summary>
    /// The second key, from the name, so a value added to the enum or moved within it changes no key.
    /// </summary>
    private static int Key(LockName name)
    {
        return BinaryPrimitives.ReadInt32LittleEndian(SHA256.HashData(Encoding.UTF8.GetBytes(name.ToString())));
    }

    /// <summary>
    /// The first key: the application's, or one of the user's for a download, so a download of one user does not skip
    /// another's.
    /// </summary>
    private int Space(LockName name)
    {
        if (!PerUser.Contains(name))
            return ApplicationKey;

        var bytes = userContext.UserId.ToByteArray();
        var space = 0;

        for (var offset = 0; offset < bytes.Length; offset += sizeof(int))
            space ^= BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset));

        return space;
    }
}
