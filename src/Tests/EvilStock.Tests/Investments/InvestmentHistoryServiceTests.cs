using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;

namespace EvilBrains.EvilStock.Tests.Investments;

public class InvestmentHistoryServiceTests
{
    private static readonly DateOnly Monday = new(2026, 1, 5);

    private static readonly DateOnly Tuesday = new(2026, 1, 6);

    private string connectionString = null!;

    private Guid cashPortfolioId;

    private Guid fundPortfolioId;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("investment_history");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        var account = new Account { Platform = Platform.Portu, Name = "Main" };
        var cash = new Portfolio { Account = account, Name = "Cash" };
        var funds = new Portfolio { Account = account, Name = "Funds" };
        var fund = new Asset { Kind = AssetKind.Fund, Symbol = "FUND", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Yahoo };
        var unpriced = new Asset { Kind = AssetKind.Fund, Symbol = "UNPRICED", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.None };

        context.Portfolios.AddRange(cash, funds);
        context.Assets.AddRange(fund, unpriced);
        context.Prices.AddRange(new Price { Asset = fund, Day = Monday, Close = 100 }, new Price { Asset = fund, Day = Tuesday, Close = 120 });
        context.Transactions.AddRange(
            Transaction(cash, TransactionKind.Deposit, (Asset.CzkId, 1000)),
            Transaction(funds, TransactionKind.Deposit, (Asset.CzkId, 500)),
            Transaction(funds, TransactionKind.Buy, (Asset.CzkId, -500), (fund.Id, 5)),
            Transaction(funds, TransactionKind.TransferIn, (unpriced.Id, 1)));

        // The in lies after the last day of every history asked here.
        var transferOut = Transaction(cash, TransactionKind.TransferOut, (Asset.CzkId, -100)) with { Day = Tuesday };
        context.Transactions.AddRange(transferOut, Transaction(funds, TransactionKind.TransferIn, (Asset.CzkId, 100)) with { Day = Tuesday.AddDays(1), TransferOutTransaction = transferOut });

        await context.SaveChangesAsync();

        this.cashPortfolioId = cash.Id;
        this.fundPortfolioId = funds.Id;
    }

    [Test]
    public async Task TheSelectionTakesOnlyItsPortfolios()
    {
        var item = await this.History([this.cashPortfolioId]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Days.Select(static day => day.Value), Is.EqualTo([1000m, 900m]));
            Assert.That(item.AssetsWithoutPrice, Is.Empty);
            Assert.That(item.UnpairedTransfers, Is.Zero, "a pair whose in lies after the last day is loaded whole");
        }
    }

    [Test]
    public async Task NoSelectionTakesEveryPortfolio()
    {
        var item = await this.History([]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Days.Select(static day => day.Value), Is.EqualTo([1500m, 1600m]));
            Assert.That(item.AssetsWithoutPrice, Is.EqualTo(["UNPRICED"]));
            Assert.That(item.UnpairedTransfers, Is.EqualTo(1));
            Assert.That(item.Period.From, Is.EqualTo(Monday), "the range starts at the first transaction");
        }
    }

    [Test]
    public async Task FromAfterToIsRejected()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new InvestmentHistoryService(context, TimeProvider.System);

        var result = await service.GetInvestmentHistory([this.fundPortfolioId], Tuesday, Monday, CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(InvestmentHistoryFailure.FromAfterTo));
    }

    [Test]
    public async Task ARangeOutsideTwoThousandToTodayIsRejected()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new InvestmentHistoryService(context, TimeProvider.System);
        var beforeFirstDay = new DateOnly(1999, 12, 31);

        var fromBefore = await service.GetInvestmentHistory(portfolioIds: null, beforeFirstDay, to: null, CancellationToken.None);
        var toBefore = await service.GetInvestmentHistory(portfolioIds: null, from: null, beforeFirstDay, CancellationToken.None);
        var toAfter = await service.GetInvestmentHistory(portfolioIds: null, from: null, DateOnly.MaxValue, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fromBefore.Value, Is.EqualTo(InvestmentHistoryFailure.FromOutOfRange));
            Assert.That(toBefore.Value, Is.EqualTo(InvestmentHistoryFailure.ToOutOfRange));
            Assert.That(toAfter.Value, Is.EqualTo(InvestmentHistoryFailure.ToOutOfRange));
        }
    }

    private static Transaction Transaction(Portfolio portfolio, TransactionKind kind, params (Guid AssetId, decimal Quantity)[] entries)
    {
        return new Transaction
        {
            Portfolio = portfolio,
            Day = Monday,
            Kind = kind,
            Entries = [.. entries.Select(static entry => new Entry { AssetId = entry.AssetId, Quantity = entry.Quantity })],
        };
    }

    private async Task<InvestmentHistoryItem> History(Guid[] portfolioIds)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new InvestmentHistoryService(context, TimeProvider.System);

        var result = await service.GetInvestmentHistory(portfolioIds, from: null, Tuesday, CancellationToken.None);

        return (InvestmentHistoryItem)result.Value;
    }
}
