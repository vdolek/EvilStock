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

namespace EvilBrains.EvilStock.Tests.Taxes;

public class TaxReportServiceTests
{
    private readonly FixedClock clock = new(new DateTimeOffset(2026, 6, 1, 12, 0, 0, TimeSpan.Zero));

    private string connectionString = null!;

    [SetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase($"tax_report_{Guid.CreateVersion7().ToString("N")[^12..]}");
    }

    [Test]
    public async Task AnEmployeeShareSaleCarriesItsFeeAndTheGrantItsRate()
    {
        var (accountId, shareId) = await this.CreateAccount();
        await this.AddPrices(
            new Price { AssetId = shareId, Day = new DateOnly(2025, 3, 10), Close = 50 },
            new Price { AssetId = shareId, Day = new DateOnly(2026, 2, 10), Close = 60 },
            new Price { AssetId = Asset.UsdId, Day = new DateOnly(2025, 3, 7), Close = 23 },
            new Price { AssetId = Asset.UsdId, Day = new DateOnly(2026, 2, 9), Close = 22 });

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var shares = new ShareEntryService(context, new PostgresDistributedLock(context, TestUserContext.Default()), new PriceDownloadSignal(), this.clock);
            await shares.AddVesting(accountId, new ShareVestingCreate { Day = new DateOnly(2025, 3, 10), Quantity = 10 }, CancellationToken.None);
            await shares.AddSale(accountId, new ShareSaleCreate { Day = new DateOnly(2026, 2, 10), Quantity = 10, PricePerShare = 60, Fee = 5 }, CancellationToken.None);
            context.ShareTaxYears.Add(new ShareTaxYear { Id = Guid.CreateVersion7(), AccountId = accountId, Year = 2025, Method = ShareTaxMethod.Custom, IncomeTaxRate = 40 });
            await context.SaveChangesAsync();
        }

        var current = (TaxReportItem)(await this.Report(year: null, rate: null, taxRate: null)).Value!;
        var uniform = (TaxReportItem)(await this.Report(year: null, rate: TaxRateKind.Uniform, taxRate: null)).Value!;
        var granted = (TaxReportItem)(await this.Report(year: 2025, rate: null, taxRate: 15)).Value!;
        var sale = current.Securities.Sales.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(current.Years, Is.EqualTo([2026, 2025]));
            Assert.That((current.Year, current.YearOpen, current.TaxRate), Is.EqualTo((2026, true, 23)), "the current year at 23 % without a choice");
            Assert.That((sale.Income, sale.Fee, sale.Cost, sale.Result), Is.EqualTo((13_200m, 110m, 11_500m, 1_590m)), "the fee transaction of the sale is its fee");
            Assert.That(current.RateOptions.Select(static option => (option.Kind, option.Available, option.Better)), Is.EqualTo([(TaxRateKind.Daily, true, true), (TaxRateKind.Uniform, false, false)]), "a year without January rates has no uniform rate");
            Assert.That((current.Rate, uniform.Rate), Is.EqualTo((TaxRateKind.Daily, TaxRateKind.Daily)), "an unavailable uniform rate is not chosen");
            Assert.That(granted.Shares.Grants.Single().Tax, Is.EqualTo(11_500m * 0.4m));
        }
    }

    [Test]
    public async Task TheCostOfSharesSoldLaterIsWhatTheirAllocationYearTaxed()
    {
        var (accountId, shareId) = await this.CreateAccount();
        Price[] prices =
        [
            new Price { AssetId = shareId, Day = new DateOnly(2024, 3, 11), Close = 100 },
            new Price { AssetId = shareId, Day = new DateOnly(2025, 3, 10), Close = 100 },
            // The dollar of 2024: 25 on the day of the grant, 23 at every month's end.
            new Price { AssetId = Asset.UsdId, Day = new DateOnly(2024, 3, 11), Close = 25 },
            .. Enumerable.Range(1, 12).Select(static month => new Price { AssetId = Asset.UsdId, Day = new DateOnly(2024, month, 28), Close = 23 }),
            new Price { AssetId = Asset.UsdId, Day = new DateOnly(2025, 3, 10), Close = 200 },
        ];
        await this.AddPrices(prices);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            var shares = new ShareEntryService(context, new PostgresDistributedLock(context, TestUserContext.Default()), new PriceDownloadSignal(), this.clock);
            await shares.AddVesting(accountId, new ShareVestingCreate { Day = new DateOnly(2024, 3, 11), Quantity = 10 }, CancellationToken.None);
            await shares.AddSale(accountId, new ShareSaleCreate { Day = new DateOnly(2025, 3, 10), Quantity = 10, PricePerShare = 100, Fee = 0 }, CancellationToken.None);
        }

        var unchosen = await this.Item(2025);
        var better = (await this.Item(2024)).Rate == TaxRateKind.Uniform ? 23_000m : 25_000m;

        await this.Choose(2024, TaxRateKind.Daily);

        var daily = await this.Item(2025);

        await this.Choose(2024, TaxRateKind.Uniform);
        await this.Choose(2025, TaxRateKind.Daily);

        var uniform = await this.Item(2025);
        var allocation = await this.Item(2024);

        await using var cardContext = TestDatabase.CreateContext(this.connectionString);
        var card = (ShareTaxYearsItem)(await new ShareTaxYearService(cardContext, this.clock).ListShareTaxYears(accountId, CancellationToken.None)).Value!;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(unchosen.Warnings.Single(static warning => warning.Kind == TaxReportWarningKind.UnchosenGrantRate).Year, Is.EqualTo(2024));
            Assert.That(unchosen.Securities.Sales.Single().Cost, Is.EqualTo(better), "without a choice the better rate of the allocation year");
            Assert.That(daily.Securities.Sales.Single().Cost, Is.EqualTo(25_000m));
            Assert.That(daily.Warnings.Select(static warning => warning.Kind), Does.Not.Contain(TaxReportWarningKind.UnchosenGrantRate));
            Assert.That(uniform.Securities.Sales.Single().Cost, Is.EqualTo(allocation.Shares.Income), "the amount taxed at allocation");
            Assert.That(uniform.Securities.Sales.Single().Cost, Is.EqualTo(23_000m), "the rate of the allocation year, whatever the year of the sale takes");
            Assert.That((allocation.Rate, uniform.Rate), Is.EqualTo((TaxRateKind.Uniform, TaxRateKind.Daily)), "each year keeps its choice");
            Assert.That(card.Years.Single(static year => year.Year == 2024).Income, Is.EqualTo(23_000m), "one amount for the income of the allocation");
        }
    }

    [Test]
    public async Task ARateOfAYearOutsideTheReportIsRefused()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        var failure = await new TaxReportService(context, TestUserContext.Default(), this.clock).ChooseRate(2020, TaxRateKind.Daily, CancellationToken.None);

        Assert.That(failure, Is.EqualTo(TaxReportFailure.InvalidYear));
    }

    private async Task Choose(int year, TaxRateKind rate)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        await new TaxReportService(context, TestUserContext.Default(), this.clock).ChooseRate(year, rate, CancellationToken.None);
    }

    private async Task<TaxReportItem> Item(int year)
    {
        return (TaxReportItem)(await this.Report(year, rate: null, taxRate: null)).Value!;
    }

    [Test]
    public async Task AYearOutsideTheReportOrAnotherTaxRateIsRefused()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That((await this.Report(year: 2020, rate: null, taxRate: null)).Value, Is.EqualTo(TaxReportFailure.InvalidYear));
            Assert.That((await this.Report(year: null, rate: null, taxRate: 20)).Value, Is.EqualTo(TaxReportFailure.InvalidTaxRate));
        }
    }

    private async Task<TaxReportResult> Report(int? year, TaxRateKind? rate, int? taxRate)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await new TaxReportService(context, TestUserContext.Default(), this.clock).GetTaxReport(year, rate, taxRate, CancellationToken.None);
    }

    private async Task AddPrices(params Price[] prices)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        context.Prices.AddRange(prices);
        await context.SaveChangesAsync();
    }

    private async Task<CreatedAccount> CreateAccount()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var share = new Asset { Id = Guid.CreateVersion7(), Kind = AssetKind.Stock, Symbol = $"SHARE-{Guid.CreateVersion7().ToString("N")[^12..]}", QuoteAssetId = Asset.UsdId, PriceSource = PriceSource.Yahoo, PriceSymbol = "SHARE" };
        var account = new Account { Platform = Platform.EmployeeShares, Name = "Acme", ShareAsset = share };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return new CreatedAccount(account.Id, share.Id);
    }

    private sealed record CreatedAccount(Guid AccountId, Guid ShareId);
}
