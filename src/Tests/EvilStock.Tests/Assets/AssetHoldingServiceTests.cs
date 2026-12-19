using EvilBrains.EvilStock.Api.Contract.Assets;
using EvilBrains.EvilStock.Business.Assets;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;

namespace EvilBrains.EvilStock.Tests.Assets;

public class AssetHoldingServiceTests
{
    private static readonly DateOnly Monday = new(2026, 1, 5);

    private static readonly DateOnly Tuesday = new(2026, 1, 6);

    private string connectionString = null!;

    private Guid tagId;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("asset_holdings");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        var account = new Account { Platform = Platform.Portu, Name = "Main" };
        var tagged = new Portfolio { Account = account, Name = "Tagged" };
        var other = new Portfolio { Account = account, Name = "Other" };
        var fund = new Asset { Kind = AssetKind.Fund, Symbol = "FUND GY", Isin = "IE0000000001", Name = "Example Fund", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Yahoo };
        var tag = new Tag { Name = "Long term" };

        context.Assets.Add(fund);
        context.Prices.AddRange(new Price { Asset = fund, Day = Monday, Close = 100 }, new Price { Asset = fund, Day = Tuesday, Close = 110 });
        context.Transactions.AddRange(
            Transaction(tagged, Monday, TransactionKind.Buy, (Asset.CzkId, -200), (fund.Id, 2)),
            Transaction(tagged, Tuesday, TransactionKind.Dividend, (Asset.CzkId, 4)) with { SubjectAsset = fund },
            Transaction(other, Monday, TransactionKind.Deposit, (Asset.CzkId, 50)));
        context.PortfolioTags.Add(new PortfolioTag { Tag = tag, Portfolio = tagged });

        await context.SaveChangesAsync();

        this.tagId = tag.Id;
    }

    [Test]
    public async Task ATagSelectsTheAssetsOfItsPortfoliosWithTheirNamesAndIncome()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new AssetHoldingService(context, TimeProvider.System);

        var result = await service.GetAssetHoldings(new SelectionQuery(PortfolioIds: null, [this.tagId], Untagged: false, AllTags: false), from: null, Tuesday, CancellationToken.None);
        var item = (AssetHoldingsItem)result.Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Assets.Select(static asset => (asset.Key, asset.Name, asset.Quantity)), Is.EqualTo([("isin-IE0000000001", "Example Fund", 2m), ("currency-CZK", "Česká koruna", -196m)]), "the deposit of the other portfolio is left out");
            Assert.That(item.Assets.Select(static asset => asset.Currency), Is.EqualTo(["CZK", "CZK"]), "a fund goes by its quote, cash by itself");
            Assert.That(item.Assets[0].Income, Is.EqualTo(4m), "the stored dividend names its fund");
            Assert.That(item.Assets[0].Portfolios.Single().Name, Is.EqualTo("Tagged"));
            Assert.That(item.From, Is.EqualTo(Monday));
        }
    }

    [Test]
    public async Task PortfoliosTogetherWithTagsAreRejected()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new AssetHoldingService(context, TimeProvider.System);

        var result = await service.GetAssetHoldings(new SelectionQuery([Guid.CreateVersion7()], [this.tagId], Untagged: false, AllTags: false), from: null, Tuesday, CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(InvestmentHistoryFailure.MixedSelection));
    }

    private static Transaction Transaction(Portfolio portfolio, DateOnly day, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return new Transaction
        {
            Portfolio = portfolio,
            Day = day,
            Kind = kind,
            Entries = entries.Select(static entry => new Entry { AssetId = entry.AssetId, Quantity = entry.Quantity }).ToList(),
        };
    }
}
