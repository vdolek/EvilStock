using EvilBrains.EvilStock.Api.Contract.Allocations;
using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Business.Allocations;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;

namespace EvilBrains.EvilStock.Tests.Allocations;

public class AllocationServiceTests
{
    private static readonly DateOnly Monday = new(2026, 1, 5);

    private static readonly DateOnly Tuesday = new(2026, 1, 6);

    private string connectionString = null!;

    private Guid cashId;

    private Guid fundsId;

    private Guid walletId;

    private Guid mainAccountId;

    private Guid bothTagId;

    private Guid cashTagId;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("allocation");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        var main = new Account { Platform = Platform.Portu, Name = "Main" };
        var cold = new Account { Platform = Platform.Trezor, Name = "Cold" };
        var cash = new Portfolio { Account = main, Name = "Cash" };
        var funds = new Portfolio { Account = main, Name = "Funds" };
        var wallet = new Portfolio { Account = cold, Name = "Wallet" };
        var fund = new Asset { Kind = AssetKind.Fund, Symbol = "FUND", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Yahoo };

        context.Portfolios.AddRange(cash, funds, wallet);
        context.Assets.Add(fund);
        context.Prices.AddRange(new Price { Asset = fund, Day = Monday, Close = 100 }, new Price { Asset = fund, Day = Tuesday, Close = 120 });
        context.Transactions.AddRange(
            Transaction(cash, TransactionKind.Deposit, (Asset.CzkId, 1000)),
            Transaction(funds, TransactionKind.Deposit, (Asset.CzkId, 500)),
            Transaction(funds, TransactionKind.Buy, (Asset.CzkId, -500), (fund.Id, 5)),
            Transaction(wallet, TransactionKind.Deposit, (Asset.CzkId, 200)));

        // Funds has no tag; Cash has both.
        var both = new Tag { Name = "Both" };
        var cashOnly = new Tag { Name = "Cash only" };

        context.Tags.AddRange(both, cashOnly);
        context.PortfolioTags.AddRange(
            new PortfolioTag { Tag = both, Portfolio = cash },
            new PortfolioTag { Tag = both, Portfolio = wallet },
            new PortfolioTag { Tag = cashOnly, Portfolio = cash });

        await context.SaveChangesAsync();

        this.cashId = cash.Id;
        this.fundsId = funds.Id;
        this.walletId = wallet.Id;
        this.mainAccountId = main.Id;
        this.bothTagId = both.Id;
        this.cashTagId = cashOnly.Id;
    }

    [Test]
    public async Task APlatformAndAnAccountHoldOnlyTheirSelectedPortfolios()
    {
        var platforms = await this.Allocation(AllocationDimension.Platform, portfolioIds: [this.cashId, this.walletId]);
        var accounts = await this.Allocation(AllocationDimension.Account, portfolioIds: [this.cashId, this.walletId]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(platforms.Parts.Select(static part => (part.Key, part.Value)), Is.EqualTo([("Portu", 1000m), ("Trezor", 200m)]));
            Assert.That(platforms.Parts[0].PortfolioIds, Is.EqualTo([this.cashId]), "the funds of the platform are not selected");

            var main = accounts.Parts[0];

            Assert.That((main.Key, main.Platform, main.Account, main.Value), Is.EqualTo((this.mainAccountId.ToString(), Platform.Portu, "Main", 1000m)));
        }
    }

    [Test]
    public async Task ByTagsTheSelectedTagsAreThePartsAsOnPřehled()
    {
        var item = await this.Allocation(AllocationDimension.Tag, tagIds: [this.cashTagId], untagged: true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                item.Parts.Select(static part => (part.Key, part.Name ?? "-", part.Value)),
                Is.EqualTo([(this.cashTagId.ToString(), "Cash only", 1000m), ("untagged", "-", 600m)]),
                "Both is not selected, so it is no part");
            Assert.That(item.Total, Is.EqualTo(1600m));
        }
    }

    [Test]
    public async Task ByTagsAllTagsAreEveryTagListed()
    {
        var all = await this.Allocation(AllocationDimension.Tag, allTags: true);
        var listed = await this.Allocation(AllocationDimension.Tag, tagIds: [this.bothTagId, this.cashTagId], untagged: true);

        Assert.That(all.Parts.Select(static part => (part.Key, part.Value)), Is.EqualTo(listed.Parts.Select(static part => (part.Key, part.Value))));
    }

    [Test]
    public async Task ByPortfoliosEachTagWithASelectedPortfolioCountsOnlyThoseAndAPortfolioCountsInEachOfItsTags()
    {
        var item = await this.Allocation(AllocationDimension.Tag, portfolioIds: [this.cashId, this.fundsId]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(
                item.Parts.Select(static part => (part.Key, part.Value)),
                Is.EquivalentTo([(this.bothTagId.ToString(), 1000m), (this.cashTagId.ToString(), 1000m), ("untagged", 600m)]),
                "the wallet of Both is not selected");
            Assert.That(item.Other, Is.Null);
        }
    }

    [Test]
    public async Task TheTotalIsTheValueOfPřehled()
    {
        var item = await this.Allocation(AllocationDimension.Kind);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var result = await new InvestmentHistoryService(context, TimeProvider.System)
            .GetInvestmentHistory(new SelectionQuery(PortfolioIds: null, TagIds: null, Untagged: false, AllTags: false), from: null, Tuesday, CancellationToken.None);
        var history = (InvestmentHistoryItem)result.Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Total, Is.EqualTo(history.Days[^1].Value));
            Assert.That(item.Parts.Select(static part => (part.Kind, part.Value)), Is.EqualTo([((AssetKind?)AssetKind.Currency, 1200m), (AssetKind.Fund, 600m)]));
        }
    }

    [Test]
    public async Task TheCurrencySplitNamesItsPartsAndItsProfitIsTheOneOfPřehled()
    {
        var item = await this.Allocation(AllocationDimension.Currency);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var result = await new InvestmentHistoryService(context, TimeProvider.System)
            .GetInvestmentHistory(new SelectionQuery(PortfolioIds: null, TagIds: null, Untagged: false, AllTags: false), from: null, Tuesday, CancellationToken.None);
        var history = (InvestmentHistoryItem)result.Value;
        var koruna = item.CurrencyEffect!.Parts.Single();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Parts.Select(static part => (part.Key, part.Kind, part.Name, part.Value)), Is.EqualTo([("CZK", (AssetKind?)AssetKind.Currency, "Česká koruna", 1800m)]));
            Assert.That(item.CurrencyEffect.Profit, Is.EqualTo(history.Period.Profit));
            Assert.That((koruna.Key, koruna.AssetCount, koruna.Cash, koruna.Fx), Is.EqualTo(("CZK", 2, 1200m, (decimal?)null)), "the koruna has no rate effect");
        }
    }

    [Test]
    public async Task AnotherSplitHasNoCurrencyEffect()
    {
        var item = await this.Allocation(AllocationDimension.Kind);

        Assert.That(item.CurrencyEffect, Is.Null);
    }

    [Test]
    public async Task PortfoliosWithTagsAreRefused()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new AllocationService(context, TimeProvider.System);

        var result = await service.GetAllocation(new SelectionQuery([this.cashId], [this.cashTagId], Untagged: false, AllTags: false), from: null, Tuesday, AllocationDimension.Kind, CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(InvestmentHistoryFailure.MixedSelection));
    }

    private static Transaction Transaction(Portfolio portfolio, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return new Transaction
        {
            Portfolio = portfolio,
            Day = Monday,
            Kind = kind,
            Entries = entries.Select(static entry => new Entry { AssetId = entry.AssetId, Quantity = entry.Quantity }).ToList(),
        };
    }

    private async Task<AllocationItem> Allocation(AllocationDimension by, Guid[]? portfolioIds = null, Guid[]? tagIds = null, bool untagged = false, bool allTags = false)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new AllocationService(context, TimeProvider.System);

        var result = await service.GetAllocation(new SelectionQuery(portfolioIds, tagIds, untagged, allTags), from: null, Tuesday, by, CancellationToken.None);

        return (AllocationItem)result.Value;
    }
}
