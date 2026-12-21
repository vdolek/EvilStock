using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Tests.Lock;

public class DistributedLockTests
{
    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateDatabase("distributed_lock");
    }

    [Test]
    public async Task AHeldLockIsRefusedUntilItsHandleIsDisposed()
    {
        await using var first = TestDatabase.CreateContext(this.connectionString);
        await using var second = TestDatabase.CreateContext(this.connectionString);

        var held = await new PostgresDistributedLock(first, TestUserContext.Default()).TryAcquire(LockName.PriceDownload, CancellationToken.None);
        var refused = await new PostgresDistributedLock(second, TestUserContext.Default()).TryAcquire(LockName.PriceDownload, CancellationToken.None);
        var other = await new PostgresDistributedLock(second, TestUserContext.Default()).TryAcquire(LockName.UserSeed, CancellationToken.None);

        await held!.DisposeAsync();
        await other!.DisposeAsync();

        await using var again = await new PostgresDistributedLock(second, TestUserContext.Default()).TryAcquire(LockName.PriceDownload, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(refused, Is.Null);
            Assert.That(other, Is.Not.Null, "another name is another lock");
            Assert.That(again, Is.Not.Null);
        }
    }

    [Test]
    public async Task ADownloadLockHoldsOnlyItsUserAndAnImportLockEveryone()
    {
        await using var first = TestDatabase.CreateContext(this.connectionString);
        await using var second = TestDatabase.CreateContext(this.connectionString);
        var user = new TestUserContext(Guid.CreateVersion7());

        await using var held = await new PostgresDistributedLock(first, user).TryAcquire(LockName.Trading212Download, CancellationToken.None);
        await using var same = await new PostgresDistributedLock(second, user).TryAcquire(LockName.Trading212Download, CancellationToken.None);
        await using var other = await new PostgresDistributedLock(second, new TestUserContext(Guid.CreateVersion7())).TryAcquire(LockName.Trading212Download, CancellationToken.None);
        await using var import = await new PostgresDistributedLock(first, user).TryAcquire(LockName.PortuImport, CancellationToken.None);
        await using var otherImport = await new PostgresDistributedLock(second, new TestUserContext(Guid.CreateVersion7())).TryAcquire(LockName.PortuImport, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(held, Is.Not.Null);
            Assert.That(same, Is.Null, "the same user's download waits");
            Assert.That(other, Is.Not.Null, "another user's download does not");
            Assert.That(import, Is.Not.Null);
            Assert.That(otherImport, Is.Null, "an import adds shared assets, so users take turns");
        }
    }

    [Test]
    public async Task ALockIsReleasedWhenItsWorkIsCancelled()
    {
        await using var first = TestDatabase.CreateContext(this.connectionString);
        await using var second = TestDatabase.CreateContext(this.connectionString);
        using var cancel = new CancellationTokenSource();

        var held = await new PostgresDistributedLock(first, TestUserContext.Default()).TryAcquire(LockName.WalletDownload, cancel.Token);

        await cancel.CancelAsync();
        await held!.DisposeAsync();

        await using var again = await new PostgresDistributedLock(second, TestUserContext.Default()).TryAcquire(LockName.WalletDownload, CancellationToken.None);

        Assert.That(again, Is.Not.Null);
    }

    [Test]
    public async Task ALockLostWithItsConnectionCancelsItsWork()
    {
        await using var first = TestDatabase.CreateContext(this.connectionString);
        await using var second = TestDatabase.CreateContext(this.connectionString);

        await using var held = await new PostgresDistributedLock(first, TestUserContext.Default()).TryAcquire(LockName.Trading212Download, CancellationToken.None);
        var lostWhileHeld = held!.Lost.IsCancellationRequested;

        var backend = await first.Database.SqlQuery<int>($"SELECT pg_backend_pid() AS \"Value\"").SingleAsync(CancellationToken.None);
        await second.Database.ExecuteSqlAsync($"SELECT pg_terminate_backend({backend})", CancellationToken.None);

        Assert.That(async () => await first.Database.ExecuteSqlAsync($"SELECT 1", CancellationToken.None), Throws.Exception);

        await using var taken = await new PostgresDistributedLock(second, TestUserContext.Default()).TryAcquire(LockName.Trading212Download, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(lostWhileHeld, Is.False);
            Assert.That(held.Lost.IsCancellationRequested, Is.True, "a lock lost with its connection cancels the work under it");
            Assert.That(taken, Is.Not.Null);
        }
    }

    [Test]
    public async Task ATransactionLockIsHeldUntilTheTransactionEnds()
    {
        await using var first = TestDatabase.CreateContext(this.connectionString);
        await using var second = TestDatabase.CreateContext(this.connectionString);

        var transaction = await first.Database.BeginTransactionAsync();

        await new PostgresDistributedLock(first, TestUserContext.Default()).AcquireForTransaction(LockName.UserSeed, CancellationToken.None);

        var during = await new PostgresDistributedLock(second, TestUserContext.Default()).TryAcquire(LockName.UserSeed, CancellationToken.None);

        await transaction.CommitAsync(CancellationToken.None);
        await transaction.DisposeAsync();

        await using var after = await new PostgresDistributedLock(second, TestUserContext.Default()).TryAcquire(LockName.UserSeed, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(during, Is.Null);
            Assert.That(after, Is.Not.Null);
        }
    }

    [Test]
    public async Task ATransactionLockOutsideATransactionThrows()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        Assert.That(async () => await new PostgresDistributedLock(context, TestUserContext.Default()).AcquireForTransaction(LockName.UserSeed, CancellationToken.None), Throws.InvalidOperationException);
    }
}
