using EvilBrains.EvilStock.Api.Contract.Incomes;
using EvilBrains.EvilStock.Business.Incomes;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;

namespace EvilBrains.EvilStock.Tests.Incomes;

public class IncomeServiceTests
{
    private static readonly DateOnly Monday = new(2026, 1, 5);

    private static readonly DateOnly Tuesday = new(2026, 1, 6);

    private string connectionString = null!;

    private Guid cashId;

    private Guid fundsId;

    private Guid walletId;

    private Guid tagId;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("income");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        var main = new Account { Platform = Platform.Portu, Name = "Main" };
        var cold = new Account { Platform = Platform.Revolut, Name = "Cold" };
        var cash = new Portfolio { Account = main, Name = "Cash" };
        var funds = new Portfolio { Account = main, Name = "Funds" };
        var wallet = new Portfolio { Account = cold, Name = "Wallet" };
        var fund = new Asset { Kind = AssetKind.Fund, Symbol = "FUND", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Yahoo };
        var tag = new Tag { Name = "Interest" };

        context.Portfolios.AddRange(cash, funds, wallet);
        context.Assets.Add(fund);
        context.Prices.Add(new Price { Asset = fund, Day = Monday, Close = 100 });
        context.Transactions.AddRange(
            Transaction(funds, Monday, TransactionKind.Deposit, (Asset.CzkId, 500)),
            Transaction(funds, Monday, TransactionKind.Buy, (Asset.CzkId, -500), (fund.Id, 5)),
            Transaction(funds, Tuesday, TransactionKind.Dividend, (Asset.CzkId, 10)) with { SubjectAsset = fund, GrossAmount = 12, GrossAssetId = Asset.CzkId },
            Transaction(cash, Monday, TransactionKind.Interest, (Asset.CzkId, 5)),
            Transaction(wallet, Tuesday, TransactionKind.Interest, (Asset.CzkId, 3)));
        context.Tags.Add(tag);
        context.PortfolioTags.AddRange(new PortfolioTag { Tag = tag, Portfolio = cash }, new PortfolioTag { Tag = tag, Portfolio = wallet });

        await context.SaveChangesAsync();

        this.cashId = cash.Id;
        this.fundsId = funds.Id;
        this.walletId = wallet.Id;
        this.tagId = tag.Id;
    }

    [Test]
    public async Task SelectedPortfoliosAnswerTheirRowsWithTheirPortfoliosAndMonthsAddUpToTheIncome()
    {
        var item = await this.Income(portfolioIds: [this.fundsId, this.cashId]);
        var dividend = item.Rows[0];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Net, Is.EqualTo(15m));
            Assert.That(item.Months.Sum(static month => month.Dividends + month.Interest + month.Staking), Is.EqualTo(item.Net));
            Assert.That(item.WithheldTax, Is.EqualTo(2m));
            Assert.That((dividend.Kind, dividend.Name, dividend.Net), Is.EqualTo((IncomeKind.Dividend, "FUND", 10m)));
            Assert.That(dividend.Portfolios.Select(static portfolio => (portfolio.PortfolioId, portfolio.Name, portfolio.Platform, portfolio.Account)), Is.EqualTo([(this.fundsId, "Funds", Platform.Portu, "Main")]));
        }
    }

    [Test]
    public async Task ATagSelectsItsPortfoliosIntoOneRowOfTheirCurrency()
    {
        var item = await this.Income(tagIds: [this.tagId]);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Net, Is.EqualTo(8m));
            Assert.That(item.Rows.Select(static row => (row.Kind, row.AssetKey)), Is.EqualTo([(IncomeKind.Interest, (string?)"currency-CZK")]));
            Assert.That(item.Rows[0].Portfolios.Select(static portfolio => portfolio.PortfolioId), Is.EqualTo([this.cashId, this.walletId]), "by platform, account and name");
        }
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

    private async Task<IncomeItem> Income(Guid[]? portfolioIds = null, Guid[]? tagIds = null)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new IncomeService(context, TimeProvider.System);

        var result = await service.GetIncome(new SelectionQuery(portfolioIds, tagIds, Untagged: false, AllTags: false), from: null, Tuesday, CancellationToken.None);

        return (IncomeItem)result.Value;
    }
}
