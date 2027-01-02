using EvilBrains.EvilStock.Api.Contract.Projections;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Projections;
using EvilBrains.EvilStock.Business.Settings;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Projections;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Prices;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Projections;

public class ProjectionServiceTests
{
    // Today is 2026-04-15 in Prague.
    private static readonly FixedClock Clock = new(new DateTimeOffset(2026, 4, 15, 10, 0, 0, TimeSpan.Zero));

    private static readonly DateOnly To = new(2026, 6, 30);

    private string connectionString = null!;

    private Guid cashPortfolioId;

    private Guid cashTagId;

    private Guid unpricedPortfolioId;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("projection");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        var account = new Account { Platform = Platform.Portu, Name = "Main" };
        var cash = new Portfolio { Account = account, Name = "Cash" };
        var other = new Portfolio { Account = account, Name = "Other" };
        var cashTag = new Tag { Name = "Cash" };

        // Cash gets 1 000 on the first day of January, February and March; Other has no tag and starts earlier.
        context.Portfolios.AddRange(cash, other);
        context.Transactions.AddRange(
            Deposit(cash, new DateOnly(2026, 1, 1), 1000),
            Deposit(cash, new DateOnly(2026, 2, 1), 1000),
            Deposit(cash, new DateOnly(2026, 3, 1), 1000),
            Deposit(other, new DateOnly(2025, 11, 10), 5000));
        var unpriced = new Portfolio { Account = account, Name = "Unpriced" };
        var held = new Asset { Kind = AssetKind.Crypto, Symbol = "LUNA", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.None };
        var sold = new Asset { Kind = AssetKind.Crypto, Symbol = "ACME", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.None };

        context.Transactions.AddRange(
            Coin(unpriced, new DateOnly(2026, 1, 1), held, 5),
            Coin(unpriced, new DateOnly(2026, 1, 1), sold, 5),
            Coin(unpriced, new DateOnly(2026, 2, 1), sold, -5));
        context.Tags.Add(cashTag);
        context.PortfolioTags.Add(new PortfolioTag { Tag = cashTag, Portfolio = cash });

        await context.SaveChangesAsync();

        this.cashPortfolioId = cash.Id;
        this.cashTagId = cashTag.Id;
        this.unpricedPortfolioId = unpriced.Id;
    }

    [Test]
    public async Task OnlyWhatIsHeldTodayWithoutAPriceIsListed()
    {
        var item = await this.Projection([this.unpricedPortfolioId], tagIds: null, from: null);

        Assert.That(item.AssetsWithoutPrice, Is.EqualTo(["LUNA"]), "the coin sold since has no say");
    }

    [Test]
    public async Task ATagTakesOnlyItsPortfolios()
    {
        var item = await this.Projection(portfolioIds: null, [this.cashTagId], from: null);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((item.Basis?.From, item.Basis?.Months, item.Basis?.AverageMonthlyDeposit), Is.EqualTo((new DateOnly(2026, 1, 1), 3, 1000d)));
            Assert.That(item.History.Select(static day => day.Day), Is.EqualTo([new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28), new DateOnly(2026, 3, 31), new DateOnly(2026, 4, 15)]), "the history ends each month and today");
            Assert.That(item.Months.Select(static month => month.Realistic.Value), Is.EqualTo([3500d, 4500d, 5500d]), "cash grows by the deposits alone, half of April left");
        }
    }

    [Test]
    public async Task TheHistoryStartsNoEarlierThanTheFirstTransaction()
    {
        var before = await this.Projection([this.cashPortfolioId], tagIds: null, new DateOnly(2025, 6, 1));
        var after = await this.Projection([this.cashPortfolioId], tagIds: null, new DateOnly(2026, 2, 1));

        using (Assert.EnterMultipleScope())
        {
            Assert.That((before.Basis?.From, before.Basis?.Months), Is.EqualTo((new DateOnly(2026, 1, 1), 3)));
            Assert.That((after.Basis?.From, after.Basis?.Months), Is.EqualTo((new DateOnly(2026, 2, 1), 2)));
        }
    }

    [Test]
    public async Task TheAnchoredReturnLeansOnTheAssumptionOfTheSelectionsKinds()
    {
        // Cash only: three months of no return against the 3 % assumed of cash.
        var item = await this.Projection([this.cashPortfolioId], tagIds: null, from: null, ProjectionModel.Anchored);
        const double weight = 3 / 123d;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Basis?.PriorAnnualReturn, Is.EqualTo(0.03).Within(1e-9));
            Assert.That(item.Basis?.HistoryWeight, Is.EqualTo(weight).Within(1e-9));
            Assert.That(item.Basis?.ExpectedAnnualReturn, Is.EqualTo(Math.Pow(1.03, 1 - weight) - 1).Within(1e-9));
            Assert.That(item.Basis?.AnnualReturn, Is.Zero.Within(1e-9), "the history's return stays its own");
            Assert.That(item.Months[0].Realistic.Value, Is.GreaterThan(3500), "the projection grows by the anchored return");
        }
    }

    private static Transaction Deposit(Portfolio portfolio, DateOnly day, decimal amount)
    {
        return new Transaction
        {
            Portfolio = portfolio,
            Day = day,
            Kind = TransactionKind.Deposit,
            Entries = [new Entry { AssetId = Asset.CzkId, Quantity = amount }],
        };
    }

    private static Transaction Coin(Portfolio portfolio, DateOnly day, Asset coin, decimal quantity)
    {
        return new Transaction
        {
            Portfolio = portfolio,
            Day = day,
            Kind = TransactionKind.Reward,
            Entries = [new Entry { Asset = coin, Quantity = quantity }],
        };
    }

    private async Task<ProjectionItem> Projection(Guid[]? portfolioIds, Guid[]? tagIds, DateOnly? from, ProjectionModel model = ProjectionModel.History)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new ProjectionService(context, new UserSettingStore(context, TestUserContext.Default(), NullLogger<UserSettingStore>.Instance), Clock);

        var result = await service.GetProjection(new SelectionQuery(portfolioIds, tagIds, Untagged: false, AllTags: false), from, To, DepositMode.Average, model, CancellationToken.None);

        return (ProjectionItem)result.Value;
    }
}
