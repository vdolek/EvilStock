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

    private static readonly DateTime UploadEnd = new(2026, 1, 5, 23, 30, 0, DateTimeKind.Utc);

    private static readonly DateTime PricesEnd = UploadEnd.AddHours(-3);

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

        // The upload ended after midnight in Prague; a later failed one brought nothing.
        context.ImportRuns.AddRange(
            new ImportRun { Source = DataSource.Portu, Account = account, Started = UploadEnd, Finished = UploadEnd, Outcome = ImportOutcome.Succeeded },
            new ImportRun { Source = DataSource.Portu, Account = account, Started = UploadEnd.AddDays(1), Finished = UploadEnd.AddDays(1), Outcome = ImportOutcome.Failed });

        // Prices come from the last download that did not fail, never from an upload.
        context.ImportRuns.AddRange(
            new ImportRun { Source = DataSource.Cnb, Started = PricesEnd, Finished = PricesEnd, Outcome = ImportOutcome.SucceededWithWarnings },
            new ImportRun { Source = DataSource.Yahoo, Started = PricesEnd.AddHours(1), Finished = PricesEnd.AddHours(1), Outcome = ImportOutcome.Failed });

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
            Assert.That(item.UnpairedTransfers, Is.Empty, "a pair whose in lies after the last day is loaded whole");
        }
    }

    [Test]
    public async Task NoSelectionTakesEveryPortfolio()
    {
        var item = await this.History([]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Days.Select(static day => day.Value), Is.EqualTo([1500m, 1600m]));
            Assert.That(item.AssetsWithoutPrice, Is.EqualTo([new AssetWithoutPriceItem { Symbol = "UNPRICED", Portfolio = "Funds" }]));
            Assert.That(item.UnpairedTransfers.Select(static transfer => (transfer.Day, transfer.Portfolio, transfer.Kind, transfer.Symbol)), Is.EqualTo([(Monday, "Funds", TransactionKind.TransferIn, "UNPRICED")]));
            Assert.That(item.Period.From, Is.EqualTo(Monday), "the range starts at the first transaction");
        }
    }

    [Test]
    public async Task ThePortfolioRowsAddUpToTheSelectionAndTheTotalStartsAtItsFirstTransaction()
    {
        var item = await this.History([], from: Tuesday);
        var last = item.Days[^1];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Period.From, Is.EqualTo(Tuesday));
            Assert.That(item.Total.From, Is.EqualTo(Monday));
            Assert.That(item.Total.Deposits, Is.EqualTo(1500m), "both deposits and the unpaired in, valued at nothing");
            Assert.That(item.Total.Profit, Is.EqualTo(last.Profit), "the profit since the first transaction is the last day's");
            Assert.That(item.Portfolios.Select(static portfolio => portfolio.Name), Is.EqualTo(["Cash", "Funds"]));
            Assert.That(item.Portfolios.Sum(static portfolio => portfolio.Value), Is.EqualTo(last.Value), "the rows add up to the selection");
            Assert.That(item.Portfolios.Sum(static portfolio => portfolio.Invested), Is.EqualTo(last.Invested));
        }
    }

    [Test]
    public async Task APortfolioHasDataAsOfThePragueDayOfItsAccountsLastSuccessfulUpload()
    {
        var item = await this.History([this.cashPortfolioId]);

        Assert.That(item.Portfolios.Single().DataAsOf, Is.EqualTo(Tuesday));
    }

    [Test]
    public async Task PricesAreAsOfTheEndOfTheLastDownloadThatDidNotFail()
    {
        var item = await this.History([]);

        Assert.That(item.PricesAsOf, Is.EqualTo(PricesEnd));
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

    private async Task<InvestmentHistoryItem> History(Guid[] portfolioIds, DateOnly? from = null)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new InvestmentHistoryService(context, TimeProvider.System);

        var result = await service.GetInvestmentHistory(portfolioIds, from, Tuesday, CancellationToken.None);

        return (InvestmentHistoryItem)result.Value;
    }
}
