using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Tests.Data;

namespace EvilBrains.EvilStock.Tests.ImportRuns;

public class AccountUploadsTests
{
    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("account_uploads");
    }

    [Test]
    public async Task AnAccountDeletedWhileTheUploadWaitedEndsTheTransaction()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var locks = new PostgresDistributedLock(context, TestUserContext.Default());

        var missing = await AccountUploads.BeginLocked(context, locks, LockName.PortuImport, Guid.CreateVersion7(), CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(missing, Is.Null);
            Assert.That(context.Database.CurrentTransaction, Is.Null, "the upload leaves no transaction open");
        }
    }
}
