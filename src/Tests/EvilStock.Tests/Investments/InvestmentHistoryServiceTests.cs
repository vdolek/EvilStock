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

    private Guid cashTagId;

    private Guid secondCashTagId;

    private Guid emptyTagId;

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

        // Funds has no tag.
        var cashTag = new Tag { Name = "Cash" };
        var secondCashTag = new Tag { Name = "Also cash" };
        var emptyTag = new Tag { Name = "Empty" };

        context.Tags.AddRange(cashTag, secondCashTag, emptyTag);
        context.PortfolioTags.AddRange(new PortfolioTag { Tag = cashTag, Portfolio = cash }, new PortfolioTag { Tag = secondCashTag, Portfolio = cash });

        await context.SaveChangesAsync();

        this.cashPortfolioId = cash.Id;
        this.fundPortfolioId = funds.Id;
        this.cashTagId = cashTag.Id;
        this.secondCashTagId = secondCashTag.Id;
        this.emptyTagId = emptyTag.Id;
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
            Assert.That(item.AssetsWithoutPrice, Is.EqualTo([new AssetWithoutPriceItem { Symbol = "UNPRICED", Portfolio = "Funds" }]));
            Assert.That(item.UnpairedTransfers, Is.EqualTo(1));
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
    public async Task APortfolioInTwoTagsCountsOnce()
    {
        var item = await this.TagHistory([this.cashTagId, this.secondCashTagId], untagged: false);
        var cash = await this.History([this.cashPortfolioId]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Days.Select(static day => day.Value), Is.EqualTo(cash.Days.Select(static day => day.Value)));
            Assert.That(item.Tags.Select(static tag => (tag.Name, tag.Value)), Is.EqualTo([("Also cash", 900m), ("Cash", 900m)]), "each tag row holds the portfolio");
        }
    }

    [Test]
    public async Task UntaggedSelectsThePortfoliosWithoutATag()
    {
        var item = await this.TagHistory([], untagged: true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Portfolios.Select(static portfolio => portfolio.Name), Is.EqualTo(["Funds"]));
            Assert.That(item.Tags.Select(static tag => (tag.TagId, tag.Name)), Is.EqualTo([((Guid?)null, (string?)null)]));
        }
    }

    [Test]
    public async Task AllTagsSelectEveryTagAndThePortfoliosWithoutOne()
    {
        var all = await this.TagHistory([], untagged: false, allTags: true);
        var listed = await this.TagHistory([this.cashTagId, this.secondCashTagId, this.emptyTagId], untagged: true);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(all.Tags.Select(static tag => (tag.TagId, tag.Value)), Is.EqualTo(listed.Tags.Select(static tag => (tag.TagId, tag.Value))), "all tags answer as every tag listed");
            Assert.That(all.Days.Select(static day => day.Value), Is.EqualTo(listed.Days.Select(static day => day.Value)));
        }
    }

    [Test]
    public async Task ATagRowIsTheHistoryOfItsPortfoliosAlone()
    {
        var item = await this.TagHistory([this.cashTagId, this.emptyTagId], untagged: true, from: Tuesday);
        var cash = await this.History([this.cashPortfolioId], from: Tuesday);
        var funds = await this.History([this.fundPortfolioId], from: Tuesday);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Tags.Select(static tag => tag.Name), Is.EqualTo(["Cash", "Empty", null]), "by name, the untagged last");
            Assert.That((item.Tags[0].Value, item.Tags[0].Profit, item.Tags[0].TimeWeightedReturn), Is.EqualTo((cash.Days[^1].Value, cash.Days[^1].Profit, cash.Period.TimeWeightedReturn)));
            Assert.That((item.Tags[2].Value, item.Tags[2].Invested, item.Tags[2].TimeWeightedReturn), Is.EqualTo((funds.Days[^1].Value, funds.Days[^1].Invested, funds.Period.TimeWeightedReturn)));
            Assert.That((item.Tags[1].Value, item.Tags[1].DataAsOf), Is.EqualTo((0m, (DateOnly?)null)), "a tag without portfolios is empty");
            Assert.That(item.Tags[0].DataAsOf, Is.EqualTo(Tuesday));
        }
    }

    [Test]
    public async Task ATagWithoutPortfoliosSelectsNothing()
    {
        var item = await this.TagHistory([this.emptyTagId], untagged: false);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Portfolios, Is.Empty);
            Assert.That(item.Days.Select(static day => day.Value), Is.All.Zero);
        }
    }

    [Test]
    public async Task PortfoliosTogetherWithTagsAreRejected()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new InvestmentHistoryService(context, TimeProvider.System);

        var result = await service.GetInvestmentHistory(new SelectionQuery([this.cashPortfolioId], [this.cashTagId], Untagged: false, AllTags: false), from: null, Tuesday, CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(InvestmentHistoryFailure.MixedSelection));
    }

    [Test]
    public async Task FromAfterToIsRejected()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new InvestmentHistoryService(context, TimeProvider.System);

        var result = await service.GetInvestmentHistory(new SelectionQuery([this.fundPortfolioId], TagIds: null, Untagged: false, AllTags: false), Tuesday, Monday, CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(InvestmentHistoryFailure.FromAfterTo));
    }

    [Test]
    public async Task ARangeOutsideTwoThousandToTodayIsRejected()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new InvestmentHistoryService(context, TimeProvider.System);
        var beforeFirstDay = new DateOnly(1999, 12, 31);

        var fromBefore = await service.GetInvestmentHistory(new SelectionQuery(PortfolioIds: null, TagIds: null, Untagged: false, AllTags: false), beforeFirstDay, to: null, CancellationToken.None);
        var toBefore = await service.GetInvestmentHistory(new SelectionQuery(PortfolioIds: null, TagIds: null, Untagged: false, AllTags: false), from: null, beforeFirstDay, CancellationToken.None);
        var toAfter = await service.GetInvestmentHistory(new SelectionQuery(PortfolioIds: null, TagIds: null, Untagged: false, AllTags: false), from: null, DateOnly.MaxValue, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fromBefore.Value, Is.EqualTo(InvestmentHistoryFailure.FromOutOfRange));
            Assert.That(toBefore.Value, Is.EqualTo(InvestmentHistoryFailure.ToOutOfRange));
            Assert.That(toAfter.Value, Is.EqualTo(InvestmentHistoryFailure.ToOutOfRange));
        }
    }

    [Test]
    public async Task AHeldAssetWithoutAPriceForOverAWeekIsReported()
    {
        var week = await this.History([this.fundPortfolioId], to: Tuesday.AddDays(7));
        var over = await this.History([this.fundPortfolioId], to: Tuesday.AddDays(8));
        var cash = await this.History([this.cashPortfolioId], to: Tuesday.AddDays(8));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(week.StalePrices, Is.Empty, "a week without a price is not reported yet");
            Assert.That(over.StalePrices, Is.EqualTo([new StalePriceItem { Symbol = "FUND", Day = Tuesday }]));
            Assert.That(cash.StalePrices, Is.Empty, "only what the selection holds is reported");
        }
    }

    [Test]
    public async Task AJumpOfAHeldPriceIsReportedAndStillUsed()
    {
        var connection = await TestDatabase.CreateMigratedDatabase("price_jumps");

        await using var context = TestDatabase.CreateContext(connection);

        var portfolio = new Portfolio { Account = new Account { Platform = Platform.Portu, Name = "Main" }, Name = "Funds" };
        var split = new Asset { Kind = AssetKind.Stock, Symbol = "SPLIT", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Yahoo };
        var wrong = new Asset { Kind = AssetKind.Stock, Symbol = "WRONG", Isin = "XS0000000001", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Yahoo };

        context.AddRange(portfolio, split, wrong);
        context.Prices.AddRange(
            new Price { Asset = split, Day = Monday, Close = 100 },
            new Price { Asset = split, Day = Tuesday, Close = 25 },
            new Price { Asset = wrong, Day = Monday, Close = 10 },
            new Price { Asset = wrong, Day = Tuesday, Close = 98 });
        context.Splits.Add(new Split { Asset = split, Day = Tuesday, Ratio = 4 });
        context.Transactions.Add(Transaction(portfolio, TransactionKind.TransferIn, (split.Id, 1), (wrong.Id, 2)));
        await context.SaveChangesAsync();

        var service = new InvestmentHistoryService(context, TimeProvider.System);
        var result = await service.GetInvestmentHistory(new SelectionQuery(PortfolioIds: null, TagIds: null, Untagged: false, AllTags: false), from: null, Tuesday, CancellationToken.None);
        var item = (InvestmentHistoryItem)result.Value;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.PriceJumps, Is.EqualTo([new PriceJumpItem { Symbol = "WRONG", AssetKey = "isin-XS0000000001", Factor = 9.8m }]));
            Assert.That(item.Days[^1].Value, Is.EqualTo(221m), "the price is used");
        }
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

    private async Task<InvestmentHistoryItem> History(Guid[] portfolioIds, DateOnly? from = null, DateOnly? to = null)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new InvestmentHistoryService(context, TimeProvider.System);

        var result = await service.GetInvestmentHistory(new SelectionQuery(portfolioIds, TagIds: null, Untagged: false, AllTags: false), from, to ?? Tuesday, CancellationToken.None);

        return (InvestmentHistoryItem)result.Value;
    }

    private async Task<InvestmentHistoryItem> TagHistory(Guid[] tagIds, bool untagged, DateOnly? from = null, bool allTags = false)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new InvestmentHistoryService(context, TimeProvider.System);

        var result = await service.GetInvestmentHistory(new SelectionQuery(PortfolioIds: null, tagIds, untagged, allTags), from, Tuesday, CancellationToken.None);

        return (InvestmentHistoryItem)result.Value;
    }
}
