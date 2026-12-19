using System.Data;
using System.Data.Common;
using EvilBrains.EvilStock.Data;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Lock;

internal sealed class PostgresLockHandle : IHeldLock
{
    private readonly ApplicationDbContext dbContext;

    private readonly int applicationKey;

    private readonly int lockKey;

    private readonly DbConnection connection;

    private readonly CancellationTokenSource lost = new();

    private bool disposed;

    public PostgresLockHandle(ApplicationDbContext dbContext, int applicationKey, int lockKey)
    {
        this.dbContext = dbContext;
        this.applicationKey = applicationKey;
        this.lockKey = lockKey;
        this.connection = dbContext.Database.GetDbConnection();
        this.connection.StateChange += this.OnStateChange;
    }

    public CancellationToken Lost => this.lost.Token;

    public async ValueTask DisposeAsync()
    {
        if (this.disposed)
            return;

        this.disposed = true;
        this.connection.StateChange -= this.OnStateChange;

        try
        {
            await this.dbContext.Database.ExecuteSqlAsync($"SELECT pg_advisory_unlock({this.applicationKey}, {this.lockKey})", CancellationToken.None);
        }
        finally
        {
            await this.dbContext.Database.CloseConnectionAsync();
            this.lost.Dispose();
        }
    }

    // A session lock ends with its connection; a reopened connection does not hold it. The callbacks run off the
    // driver's call stack.
    private void OnStateChange(object? sender, StateChangeEventArgs change)
    {
        if (this.disposed || change.CurrentState is not (ConnectionState.Closed or ConnectionState.Broken))
            return;

        try
        {
            _ = this.lost.CancelAsync();
        }
        catch (ObjectDisposedException)
        {
            // Disposed by the holder meanwhile.
        }
    }
}
