using EvilBrains.EvilStock.Api.Contract.Transactions;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Transactions;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;

namespace EvilBrains.EvilStock.Tests.Transactions;

public class TransactionListServiceTests
{
    private static readonly DateOnly January = new(2026, 1, 5);

    private static readonly DateOnly February = new(2026, 2, 5);

    private static readonly TransactionListQuery All = new(
        Selection: new SelectionQuery(PortfolioIds: null, TagIds: null, Untagged: false, AllTags: false),
        From: null,
        To: null,
        Groups: null,
        AssetKey: null,
        Search: null,
        GroupByDay: false,
        Page: 1,
        PageSize: 50);

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("transaction_list");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        var account = new Account { Platform = Platform.Portu, Name = "Main" };
        var portfolio = new Portfolio { Account = account, Name = "Dlouhodobé" };
        var fund = new Asset { Kind = AssetKind.Fund, Symbol = "FUND GY", Isin = "IE0000000001", Name = "Example Fund", QuoteAssetId = Asset.CzkId, PriceSource = PriceSource.Yahoo };

        context.Assets.Add(fund);
        context.Prices.Add(new Price { Asset = fund, Day = January, Close = 100 });
        context.Transactions.AddRange(
            Transaction(portfolio, January, TransactionKind.Deposit, (Asset.CzkId, 1000)),
            Transaction(portfolio, January, TransactionKind.Buy, (Asset.CzkId, -300), (fund.Id, 3)) with { Fee = 2 },
            Transaction(portfolio, February, TransactionKind.Buy, (Asset.CzkId, -200), (fund.Id, 2)),
            Transaction(portfolio, February, TransactionKind.Dividend, (Asset.CzkId, 7)) with { SubjectAsset = fund });

        await context.SaveChangesAsync();
    }

    [Test]
    public async Task TheListIsTheNewestFirstByMonthAndOnePage()
    {
        var item = await this.List(All with { PageSize = 2 });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Items.Select(static row => row.Day), Is.All.EqualTo(February));
            Assert.That(item.Total, Is.EqualTo(4));
            Assert.That(item.Months.Select(static month => (month.Month, month.Count, month.Bought)), Is.EqualTo([(new DateOnly(2026, 2, 1), 2, 200m), (new DateOnly(2026, 1, 1), 2, 300m)]));
            Assert.That(item.Items.Single(static row => row.Kind == JournalKind.Dividend).Asset?.Name, Is.EqualTo("Example Fund"), "a dividend is about its fund");
        }
    }

    [Test]
    public async Task TheSearchIgnoresCaseAndDiacriticsAndTheGroupsCountWhatItLeaves()
    {
        var item = await this.List(All with { Groups = [JournalGroup.Buys], Search = "DLOUHODOBE" });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.Items.Select(static row => (row.Kind, row.Quantity, row.Price, row.Fee)), Is.EqualTo([(JournalKind.Buy, (decimal?)2m, (decimal?)100m, (decimal?)null), (JournalKind.Buy, 3m, 100m, 2m)]));
            Assert.That(item.Groups.Where(static group => group.Count > 0).Select(static group => (group.Group, group.Count)), Is.EqualTo([(JournalGroup.Buys, 2), (JournalGroup.Deposits, 1), (JournalGroup.Income, 1)]));
            Assert.That(item.Summary.Bought, Is.EqualTo(500m));
        }
    }

    [Test]
    public async Task TheAssetKeepsOnlyItsRows()
    {
        var item = await this.List(All with { AssetKey = "currency-CZK" });

        Assert.That(item.Items.Select(static row => row.Kind), Is.EqualTo([JournalKind.Deposit]));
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

    private async Task<TransactionListItem> List(TransactionListQuery query)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new TransactionListService(context, TimeProvider.System);

        var result = await service.GetTransactions(query, CancellationToken.None);

        return (TransactionListItem)result.Value;
    }
}
