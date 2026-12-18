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
            .Where(static asset => asset.Kind == AssetKind.Stock || asset.Kind == AssetKind.Crypto)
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
    public async Task ACoinPortfolioCarriesTheNameOfItsCoin()
    {
        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var bitcoin = new Asset { Kind = AssetKind.Crypto, Symbol = "BTC", Name = "Bitcoin", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo };
            var unnamed = new Asset { Kind = AssetKind.Crypto, Symbol = "XYZ", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo };
            var wallet = new Account { Platform = Platform.Trezor, Name = "Wallet" };
            var main = new Account { Platform = Platform.Portu, Name = "Main" };

            context.Assets.AddRange(bitcoin, unnamed);
            context.Transactions.AddRange(
                Bought(new Portfolio { Account = wallet, Name = "BTC" }, bitcoin.Id),
                Bought(new Portfolio { Account = wallet, Name = "XYZ" }, unnamed.Id),
                Bought(new Portfolio { Account = main, Name = "BTC" }, Asset.EurId));
            await context.SaveChangesAsync();
        }

        await using var listContext = TestDatabase.CreateContext(this.connectionString);
        var items = await new AccountService(listContext, new StockService(listContext, new FakeYahooClient(), new FixedClock(Now))).ListAccounts(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(items.Single(static item => item.Platform == Platform.Trezor).Portfolios.Select(static portfolio => (portfolio.Name, portfolio.CoinName)), Is.EqualTo([("BTC", "Bitcoin"), ("XYZ", null)]), "a coin without a stored name has none");
            Assert.That(items.Single(static item => item.Platform == Platform.Portu).Portfolios.Single().CoinName, Is.Null, "a portfolio named like a coin it does not hold has no coin name");
        }
    }

    [Test]
    public async Task AnEmployeeSharesAccountTakesItsVerifiedStock()
    {
        this.yahoo.Charts["ACME"] = new PriceChart("USD", [new DayClose(new DateOnly(2026, 5, 29), 8.5m)], Splits: [], Name: "Acme Corp.", Exchange: "NYSE", InstrumentType: "EQUITY");
        this.yahoo.Charts["SHEL.L"] = new PriceChart("GBP", [new DayClose(new DateOnly(2026, 5, 29), 27.4m)], Splits: [], Name: "Shell plc", Exchange: "LSE", InstrumentType: "EQUITY");

        var created = await this.Create(Platform.EmployeeShares, "Acme", " acme ");
        var missing = await this.Create(Platform.EmployeeShares, "None");
        var notAllowed = await this.Create(Platform.Portu, "Main", "ACME");
        var unknown = await this.Create(Platform.EmployeeShares, "Unknown", "NOPE");
        var pounds = await this.Create(Platform.EmployeeShares, "Shell", "SHEL.L");

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var listed = await new AccountService(context, new StockService(context, this.yahoo, new FixedClock(Now))).ListAccounts(CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(((AccountItem)created.Value).Share, Is.EqualTo(new AccountShareItem { Symbol = "ACME", Name = "Acme Corp.", Exchange = "NYSE", Currency = "USD" }));
            Assert.That(listed.Single().Share, Is.EqualTo(((AccountItem)created.Value).Share));
            Assert.That(missing.Value, Is.EqualTo(AccountCreateFailure.ShareMissing));
            Assert.That(notAllowed.Value, Is.EqualTo(AccountCreateFailure.ShareNotAllowed));
            Assert.That(unknown.Value, Is.EqualTo(AccountCreateFailure.ShareNotFound));
            Assert.That(pounds.Value, Is.TypeOf<StockRejection>(), "a stock in a currency the evidence does not keep is refused");
            Assert.That(await context.Assets.CountAsync(static asset => asset.Kind == AssetKind.Stock), Is.EqualTo(1), "a refused account adds no asset");
        }
    }

    [Test]
    public async Task ARenameKeepsTheNameUniqueOnThePlatformAndLeavesTrading212Alone()
    {
        var main = (AccountItem)(await this.Create(Platform.Portu, "Main")).Value!;
        var pension = (AccountItem)(await this.Create(Platform.Portu, "Pension")).Value!;
        var invest = (AccountItem)(await this.Create(Platform.Trading212, "Invest")).Value!;

        var renamed = await this.Rename(main.Id, " Classic ");
        var duplicate = await this.Rename(pension.Id, "Classic");
        var trading212 = await this.Rename(invest.Id, "Other");
        var missing = await this.Rename(Guid.NewGuid(), "Other");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(((AccountItem)renamed.Value).Name, Is.EqualTo("Classic"), "the name is stored trimmed");
            Assert.That(duplicate.Value, Is.EqualTo(AccountFailure.DuplicateName));
            Assert.That(trading212.Value, Is.EqualTo(AccountFailure.NotRenamable), "the download finds its account by the configured name");
            Assert.That(missing.Value, Is.EqualTo(AccountFailure.NotFound));
        }
    }

    private async Task<AccountRenameResult> Rename(Guid accountId, string name)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new AccountService(context, new StockService(context, this.yahoo, new FixedClock(Now)));

        return await service.RenameAccount(accountId, new AccountUpdate { Name = name }, CancellationToken.None);
    }

    private async Task<AccountCreateResult> Create(Platform platform, string name, string? shareSymbol = null)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new AccountService(context, new StockService(context, this.yahoo, new FixedClock(Now)));

        return await service.CreateAccount(new AccountCreate { Platform = platform, Name = name, ShareSymbol = shareSymbol }, CancellationToken.None);
    }

    private static Transaction Bought(Portfolio portfolio, Guid assetId)
    {
        return new Transaction
        {
            Portfolio = portfolio,
            Day = new DateOnly(2026, 5, 29),
            Kind = TransactionKind.Buy,
            Entries = [new Entry { AssetId = assetId, Quantity = 1 }],
        };
    }
}
