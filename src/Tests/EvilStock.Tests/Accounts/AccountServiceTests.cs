using EvilBrains.EvilStock.Api.Contract.Accounts;
using EvilBrains.EvilStock.Business.Accounts;
using EvilBrains.EvilStock.Business.Stocks;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Prices;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Prices;
using EvilBrains.EvilStock.Tests.Prices.Yahoo;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Tests.Accounts;

public class AccountServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly FakeYahooClient yahoo = new();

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
        await context.Assets
            .Where(static asset => asset.Kind == AssetKind.Stock)
            .ExecuteDeleteAsync();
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
        var items = await new AccountService(listContext, new StockService(listContext, new FakeYahooClient(), new FixedClock(Now))).ListAccounts(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(items.Select(static item => (item.Platform, item.Name)), Is.EqualTo([(Platform.Portu, "Main"), (Platform.Trading212, "Invest")]));
            Assert.That(items[0].Portfolios.Select(static portfolio => portfolio.Name), Is.EqualTo(["Alpha", "Zeta"]));
        }
    }

    [Test]
    public async Task AnEmployeeSharesAccountTakesItsVerifiedStock()
    {
        this.yahoo.Charts["SMWB"] = new PriceChart("USD", [new DayClose(new DateOnly(2026, 5, 29), 8.5m)], Splits: [], Name: "Similarweb Ltd.", Exchange: "NYSE", InstrumentType: "EQUITY");
        this.yahoo.Charts["SHEL.L"] = new PriceChart("GBP", [new DayClose(new DateOnly(2026, 5, 29), 27.4m)], Splits: [], Name: "Shell plc", Exchange: "LSE", InstrumentType: "EQUITY");

        var created = await this.Create(Platform.EmployeeShares, "Similarweb", " smwb ");
        var missing = await this.Create(Platform.EmployeeShares, "None");
        var notAllowed = await this.Create(Platform.Portu, "Main", "SMWB");
        var unknown = await this.Create(Platform.EmployeeShares, "Unknown", "NOPE");
        var pounds = await this.Create(Platform.EmployeeShares, "Shell", "SHEL.L");

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var listed = await new AccountService(context, new StockService(context, this.yahoo, new FixedClock(Now))).ListAccounts(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(((AccountItem)created.Value).Share, Is.EqualTo(new AccountShareItem { Symbol = "SMWB", Name = "Similarweb Ltd.", Exchange = "NYSE", Currency = "USD" }));
            Assert.That(listed.Single().Share, Is.EqualTo(((AccountItem)created.Value).Share));
            Assert.That(missing.Value, Is.EqualTo(AccountCreateFailure.ShareMissing));
            Assert.That(notAllowed.Value, Is.EqualTo(AccountCreateFailure.ShareNotAllowed));
            Assert.That(unknown.Value, Is.EqualTo(AccountCreateFailure.ShareNotFound));
            Assert.That(pounds.Value, Is.TypeOf<StockRejection>(), "a stock in a currency the evidence does not keep is refused");
            Assert.That(await context.Assets.CountAsync(static asset => asset.Kind == AssetKind.Stock), Is.EqualTo(1), "a refused account adds no asset");
        }
    }

    private async Task<AccountCreateResult> Create(Platform platform, string name, string? shareSymbol = null)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new AccountService(context, new StockService(context, this.yahoo, new FixedClock(Now)));

        return await service.CreateAccount(new AccountCreate { Platform = platform, Name = name, ShareSymbol = shareSymbol }, CancellationToken.None);
    }
}
