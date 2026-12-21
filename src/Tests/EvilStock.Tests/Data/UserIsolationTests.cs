using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.SourceKeys;
using EvilBrains.EvilStock.Domain.Taxes;
using EvilBrains.EvilStock.Domain.Wallets;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Tests.Data;

public class UserIsolationTests
{
    private static readonly Type[] Shared =
        [typeof(Asset), typeof(Price), typeof(Split), typeof(BenchmarkValue), typeof(User), typeof(RefreshToken), typeof(KnownDevice), typeof(LoginFailure)];

    private static readonly byte[] Ciphertext = [1];

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("user_isolation");
    }

    [Test]
    public void EveryEntityBelongsToAUserOrIsNamedShared()
    {
        using var context = TestDatabase.CreateContext("Host=localhost");

        var unowned = context.Model
            .GetEntityTypes()
            .Select(static type => type.ClrType)
            .Where(static type => !typeof(IUserEntity).IsAssignableFrom(type) && !typeof(ISharedOrUserEntity).IsAssignableFrom(type))
            .ToList();

        Assert.That(unowned, Is.EquivalentTo(Shared), "a new entity either belongs to a user or is shared on purpose");
    }

    [Test]
    public async Task AUsersRowsAreReadByNoOtherUserAndWithoutAUser()
    {
        var (owner, other) = await this.AddUsers();

        await this.AddData(owner);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await this.Count(owner), Is.All.Positive, "the owner reads every kind of their rows");
            Assert.That(await this.Count(other), Is.All.Zero, "another user reads none of them");
            Assert.That(await this.Count(new TestUserContext()), Is.All.Zero, "without a user nothing is read");
        }
    }

    [Test]
    public async Task ARunOfNoUserIsReadByEveryUser()
    {
        var (owner, other) = await this.AddUsers();
        var started = DateTime.UtcNow;
        var runId = Guid.CreateVersion7();

        await using (var nobody = TestDatabase.CreateContext(this.connectionString, new TestUserContext()))
        {
            nobody.ImportRuns.Add(new ImportRun { Id = runId, Source = DataSource.Cnb, Started = started, Finished = started, Outcome = ImportOutcome.Succeeded });
            await nobody.SaveChangesAsync();
        }

        await using var ownerContext = TestDatabase.CreateContext(this.connectionString, owner);
        await using var otherContext = TestDatabase.CreateContext(this.connectionString, other);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await ownerContext.ImportRuns.AnyAsync(run => run.Id == runId), Is.True);
            Assert.That(await otherContext.ImportRuns.AnyAsync(run => run.Id == runId), Is.True, "a price download's run is shared");
        }
    }

    [Test]
    public async Task ANewRowTakesTheCurrentUserAndNeedsOne()
    {
        var (owner, _) = await this.AddUsers();
        var tag = new Tag { Name = "Stamped" };

        await using (var context = TestDatabase.CreateContext(this.connectionString, owner))
        {
            context.Tags.Add(tag);
            await context.SaveChangesAsync();
        }

        await using var nobody = TestDatabase.CreateContext(this.connectionString, new TestUserContext());
        var stored = await nobody.Tags.IgnoreQueryFilters([ApplicationDbContext.UserFilter]).SingleAsync(row => row.Id == tag.Id);

        nobody.Tags.Add(new Tag { Name = "Nobody's" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(stored.UserId, Is.EqualTo(owner.UserId));
            Assert.That(async () => await nobody.SaveChangesAsync(), Throws.InvalidOperationException, "a user's row is never written without a user");
        }
    }

    [Test]
    public async Task AnotherUsersRowIsNeitherChangedNorDeleted()
    {
        var (owner, other) = await this.AddUsers();
        var data = await this.AddData(owner);

        await using (var context = TestDatabase.CreateContext(this.connectionString, other))
        {
            await context.Tags.ExecuteDeleteAsync();
            await context.Accounts.ExecuteUpdateAsync(static setters => setters.SetProperty(static account => account.Name, "Taken"));
        }

        await using var claimed = TestDatabase.CreateContext(this.connectionString, other);
        claimed.Tags.Update(new Tag { Id = data.TagId, UserId = owner.UserId, Name = "Taken" });

        await using var disguised = TestDatabase.CreateContext(this.connectionString, other);
        disguised.Tags.Update(new Tag { Id = data.TagId, UserId = other.UserId, Name = "Taken" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(async () => await claimed.SaveChangesAsync(), Throws.InvalidOperationException, "a row of another user is refused before the database");
            Assert.That(async () => await disguised.SaveChangesAsync(), Throws.InstanceOf<DbUpdateConcurrencyException>(), "an update matches the user as well as the key");
        }

        await using var check = TestDatabase.CreateContext(this.connectionString, owner);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(await check.Tags.Select(static tag => tag.Name).SingleAsync(), Is.EqualTo("Core"));
            Assert.That(await check.Accounts.Select(static account => account.Name).SingleAsync(), Is.EqualTo("Main"));
        }
    }

    [Test]
    public async Task TheDatabaseRefusesARowUnderAnotherUsersParent()
    {
        var (owner, other) = await this.AddUsers();
        var data = await this.AddData(owner);

        await using var context = TestDatabase.CreateContext(this.connectionString, other);

        context.Portfolios.Add(new Portfolio { AccountId = data.AccountId, Name = "Foreign" });

        Assert.That(async () => await context.SaveChangesAsync(), Throws.InstanceOf<DbUpdateException>(), "a portfolio carries the user of its account");
    }

    private async Task<(TestUserContext Owner, TestUserContext Other)> AddUsers()
    {
        var owner = new TestUserContext(Guid.CreateVersion7());
        var other = new TestUserContext(Guid.CreateVersion7());

        await TestDatabase.AddUser(this.connectionString, owner.UserId, $"{owner.UserId:N}@example.com");
        await TestDatabase.AddUser(this.connectionString, other.UserId, $"{other.UserId:N}@example.com");

        return (owner, other);
    }

    private async Task<UserData> AddData(TestUserContext user)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString, user);
        var started = DateTime.UtcNow;
        var account = new Account { Platform = Platform.Portu, Name = "Main" };
        var portfolio = new Portfolio { Account = account, Name = "Main" };
        var run = new ImportRun { UserId = user.UserId, Source = DataSource.Portu, Account = account, Started = started, Finished = started, Outcome = ImportOutcome.Succeeded };
        var record = new RawRecord { ImportRun = run, Line = 2, Content = "{}" };
        var tag = new Tag { Name = "Core" };

        context.Transactions.Add(new Transaction
        {
            Portfolio = portfolio,
            Day = new DateOnly(2026, 3, 10),
            Kind = TransactionKind.Deposit,
            RawRecord = record,
            Entries = [new Entry { AssetId = Asset.CzkId, Quantity = 100 }],
        });
        context.PortfolioTags.Add(new PortfolioTag { Tag = tag, Portfolio = portfolio });
        context.WalletAddresses.Add(new WalletAddress { Account = account, Network = WalletNetwork.Bitcoin, Address = "bc1qexample" });
        context.ShareTaxYears.Add(new ShareTaxYear { Account = account, Year = 2026, Method = ShareTaxMethod.Business });
        context.SourceKeys.Add(new SourceKey { Source = KeySource.Trading212, Secret = Ciphertext, Hint = "…01", Saved = started });

        await context.SaveChangesAsync();

        return new UserData(account.Id, tag.Id);
    }

    private async Task<int[]> Count(TestUserContext user)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString, user);

        int[] counts =
        [
            await context.Accounts.CountAsync(),
            await context.Portfolios.CountAsync(),
            await context.Transactions.CountAsync(),
            await context.Entries.CountAsync(),
            await context.ImportRuns.CountAsync(static run => run.Source == DataSource.Portu),
            await context.RawRecords.CountAsync(),
            await context.Tags.CountAsync(),
            await context.PortfolioTags.CountAsync(),
            await context.WalletAddresses.CountAsync(),
            await context.ShareTaxYears.CountAsync(),
            await context.SourceKeys.CountAsync(),
        ];

        return counts;
    }

    private sealed record UserData(Guid AccountId, Guid TagId);
}
