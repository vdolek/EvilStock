using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Tests.Data;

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

        var held = await new PostgresDistributedLock(first).TryAcquire(LockName.PriceDownload, CancellationToken.None);
        var refused = await new PostgresDistributedLock(second).TryAcquire(LockName.PriceDownload, CancellationToken.None);
        var other = await new PostgresDistributedLock(second).TryAcquire(LockName.UserSeed, CancellationToken.None);

        await held!.DisposeAsync();
        await other!.DisposeAsync();

        await using var again = await new PostgresDistributedLock(second).TryAcquire(LockName.PriceDownload, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(refused, Is.Null);
            Assert.That(other, Is.Not.Null, "another name is another lock");
            Assert.That(again, Is.Not.Null);
        }
    }

    [Test]
    public async Task ATransactionLockIsHeldUntilTheTransactionEnds()
    {
        await using var first = TestDatabase.CreateContext(this.connectionString);
        await using var second = TestDatabase.CreateContext(this.connectionString);

        var transaction = await first.Database.BeginTransactionAsync();

        await new PostgresDistributedLock(first).AcquireForTransaction(LockName.UserSeed, CancellationToken.None);

        var during = await new PostgresDistributedLock(second).TryAcquire(LockName.UserSeed, CancellationToken.None);

        await transaction.CommitAsync();
        await transaction.DisposeAsync();

        await using var after = await new PostgresDistributedLock(second).TryAcquire(LockName.UserSeed, CancellationToken.None);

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

        Assert.That(async () => await new PostgresDistributedLock(context).AcquireForTransaction(LockName.UserSeed, CancellationToken.None), Throws.InvalidOperationException);
    }
}
