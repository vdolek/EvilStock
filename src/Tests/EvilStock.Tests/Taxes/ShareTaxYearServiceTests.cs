using EvilBrains.EvilStock.Api.Contract.Shares;
using EvilBrains.EvilStock.Api.Contract.Taxes;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Business.Shares;
using EvilBrains.EvilStock.Business.Taxes;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Taxes;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Prices;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Tests.Taxes;

public class ShareTaxYearServiceTests
{
    private readonly FixedClock clock = new(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("share_tax_year");
    }

    [SetUp]
    public async Task ClearAccounts()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Entries.ExecuteDeleteAsync();
        await context.Transactions.ExecuteDeleteAsync();
        await context.Portfolios.ExecuteDeleteAsync();
        await context.ShareTaxYears.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
        await context.Prices.ExecuteDeleteAsync();
        await context.Assets
            .Where(static asset => asset.Id != Asset.CzkId && asset.Id != Asset.EurId && asset.Id != Asset.UsdId)
            .ExecuteDeleteAsync();
    }

    [Test]
    public async Task AYearSetReplacedAndDeletedListsWithTheIncomeOfItsGrants()
    {
        var (accountId, shareId) = await this.CreateAccount(Platform.EmployeeShares);

        await this.Vest(accountId, "2025-03-10", 10);
        await this.AddPrices(new Price { AssetId = shareId, Day = new DateOnly(2025, 3, 10), Close = 50 }, new Price { AssetId = Asset.UsdId, Day = new DateOnly(2025, 3, 7), Close = 23 });

        var set = await this.Run(async service => await service.SetShareTaxYear(accountId, 2025, Setting(ShareTaxMethod.Business), CancellationToken.None));
        await this.Run(async service => await service.SetShareTaxYear(accountId, 2026, Setting(ShareTaxMethod.Employment), CancellationToken.None));
        await this.Run(async service => await service.SetShareTaxYear(accountId, 2026, Setting(ShareTaxMethod.Custom) with { IncomeTaxRate = 40 }, CancellationToken.None));
        var listed = (ShareTaxYearsItem)(await this.Run(async service => await service.ListShareTaxYears(accountId, CancellationToken.None))).Value!;
        var deleted = await this.Run(async service => await service.DeleteShareTaxYear(accountId, 2026, CancellationToken.None));
        var deletedAgain = await this.Run(async service => await service.DeleteShareTaxYear(accountId, 2026, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(((ShareTaxYearItem)set.Value!).Tax, Is.EqualTo(11_500m * 0.4581m), "10 shares at 50 USD and 23 Kč");
            Assert.That(listed.Years.Select(static year => (year.Year, year.Setting?.Method, year.Marginal, year.Income)), Is.EqualTo([(2026, (ShareTaxMethod?)ShareTaxMethod.Custom, (decimal?)0.4m, 0m), (2025, ShareTaxMethod.Business, 0.4581m, 11_500m)]));
            Assert.That(listed.Defaults.Select(static setting => setting.Method), Is.EqualTo(Enum.GetValues<ShareTaxMethod>()));
            Assert.That(deleted, Is.Null);
            Assert.That(deletedAgain, Is.EqualTo(ShareTaxYearFailure.YearNotFound));
        }
    }

    [Test]
    public async Task AGrantWithoutAPriceMarksItsYearIncomplete()
    {
        var (accountId, shareId) = await this.CreateAccount(Platform.EmployeeShares);

        await this.Vest(accountId, "2025-01-10", 5);
        await this.Vest(accountId, "2025-03-10", 10);
        await this.AddPrices(new Price { AssetId = shareId, Day = new DateOnly(2025, 3, 10), Close = 50 }, new Price { AssetId = Asset.UsdId, Day = new DateOnly(2025, 1, 2), Close = 23 });

        var listed = (ShareTaxYearsItem)(await this.Run(async service => await service.ListShareTaxYears(accountId, CancellationToken.None))).Value!;

        Assert.That(listed.Years.Select(static year => (year.Year, year.Income, year.Incomplete)), Is.EqualTo([(2025, 11_500m, true)]), "the grant before the first price is left out and flagged");
    }

    [Test]
    public async Task AnotherAccountOrAYearOutOfRangeIsRefused()
    {
        var (otherId, _) = await this.CreateAccount(Platform.Revolut);
        var (accountId, _) = await this.CreateAccount(Platform.EmployeeShares);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Run(async service => await service.ListShareTaxYears(otherId, CancellationToken.None))).Value, Is.EqualTo(ShareTaxYearFailure.AccountNotFound));
            Assert.That((await this.Run(async service => await service.SetShareTaxYear(accountId, 1999, Setting(ShareTaxMethod.Business), CancellationToken.None))).Value, Is.EqualTo(ShareTaxYearFailure.InvalidYear));
            Assert.That((await this.Run(async service => await service.SetShareTaxYear(accountId, 2028, Setting(ShareTaxMethod.Business), CancellationToken.None))).Value, Is.EqualTo(ShareTaxYearFailure.InvalidYear), "at most next year");
        }
    }

    private static ShareTaxYearSetting Setting(ShareTaxMethod method)
    {
        var defaults = ShareTaxRate.Defaults(method);

        return new ShareTaxYearSetting
        {
            Method = method,
            IncomeTaxRate = defaults.IncomeTaxRate,
            SocialRate = defaults.SocialRate,
            SocialBase = defaults.SocialBase,
            HealthRate = defaults.HealthRate,
            HealthBase = defaults.HealthBase,
            AboveSocialMaximum = defaults.AboveSocialMaximum,
        };
    }

    private async Task<T> Run<T>(Func<ShareTaxYearService, Task<T>> action)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await action(new ShareTaxYearService(context, this.clock));
    }

    private async Task Vest(Guid accountId, string day, int quantity)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var shares = new ShareEntryService(context, new PostgresDistributedLock(context, TestUserContext.Default()), new PriceDownloadSignal(), this.clock);

        await shares.AddVesting(accountId, new ShareVestingCreate { Day = DateOnly.Parse(day, CultureInfo.InvariantCulture), Quantity = quantity }, CancellationToken.None);
    }

    private async Task AddPrices(params Price[] prices)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        context.Prices.AddRange(prices);
        await context.SaveChangesAsync();
    }

    private async Task<CreatedAccount> CreateAccount(Platform platform)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var share = platform == Platform.EmployeeShares
            ? new Asset { Id = Guid.CreateVersion7(), Kind = AssetKind.Stock, Symbol = "SHARE", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo, PriceSymbol = "SHARE" }
            : null;
        var account = new Account { Platform = platform, Name = platform.ToString(), ShareAsset = share };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return new CreatedAccount(account.Id, share?.Id ?? Guid.Empty);
    }

    private sealed record CreatedAccount(Guid AccountId, Guid ShareId);
}
