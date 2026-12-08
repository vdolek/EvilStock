using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Investments;

public class AccountServiceTests
{
    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("account_service");
    }

    [SetUp]
    public async Task ClearAccounts()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Accounts.ExecuteDeleteAsync();
    }

    [Test]
    public async Task ADuplicateNameOnThePlatformIsRejected()
    {
        await this.Create(Platform.Portu, "Main");

        var duplicate = await this.Create(Platform.Portu, " Main ");
        var otherPlatform = await this.Create(Platform.Revolut, "Main");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(duplicate.Value, Is.EqualTo(AccountCreateFailure.DuplicateName), "the name is compared trimmed");
            Assert.That(otherPlatform.Value, Is.TypeOf<AccountItem>());
            Assert.That(await context.Accounts.CountAsync(), Is.EqualTo(2));
        }
    }

    [Test]
    public async Task AWhitespaceNameIsRejected()
    {
        var result = await this.Create(Platform.Portu, "   ");

        Assert.That(result.Value, Is.EqualTo(AccountCreateFailure.InvalidName));
    }

    [Test]
    public async Task TheListCarriesThePortfoliosByName()
    {
        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var account = new Account { Platform = Platform.Portu, Name = "Main" };

            context.Portfolios.AddRange(new Portfolio { Account = account, Name = "Zeta" }, new Portfolio { Account = account, Name = "Alpha" });
            context.Accounts.Add(new Account { Platform = Platform.Trading212, Name = "Invest" });
            await context.SaveChangesAsync();
        }

        await using var listContext = TestDatabase.CreateContext(this.connectionString);
        var items = await new AccountService(listContext, NullLogger<AccountService>.Instance).ListAccounts(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(items.Select(static item => (item.Platform, item.Name)), Is.EqualTo([(Platform.Portu, "Main"), (Platform.Trading212, "Invest")]));
            Assert.That(items[0].Portfolios.Select(static portfolio => portfolio.Name), Is.EqualTo(["Alpha", "Zeta"]));
        }
    }

    private async Task<AccountCreateResult> Create(Platform platform, string name)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new AccountService(context, NullLogger<AccountService>.Instance);

        return await service.CreateAccount(new AccountCreate { Platform = platform, Name = name }, CancellationToken.None);
    }
}
