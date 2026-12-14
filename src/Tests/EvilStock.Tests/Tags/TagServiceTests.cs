using EvilBrains.EvilStock.Api.Contract.Tags;
using EvilBrains.EvilStock.Business.Tags;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Tags;

public class TagServiceTests
{
    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("tag_service");
    }

    [SetUp]
    public async Task ClearTagsAndAccounts()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Tags.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
    }

    [Test]
    public async Task ADuplicateNameIsRejectedOnCreateAndRename()
    {
        await this.Create("Akcie");
        var other = (TagItem)(await this.Create("Krypto")).Value!;

        var duplicate = await this.Create(" Akcie ");
        var otherCase = await this.Create("akcie");
        var renamed = await this.Run(async service => await service.RenameTag(other.Id, new TagUpdate { Name = "Akcie" }, CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(duplicate.Value, Is.EqualTo(TagFailure.DuplicateName), "the name is compared trimmed");
            Assert.That(otherCase.Value, Is.TypeOf<TagItem>(), "names differ in letter case");
            Assert.That(renamed.Value, Is.EqualTo(TagFailure.DuplicateName));
        }
    }

    [Test]
    public async Task AWhitespaceNameIsRejected()
    {
        var result = await this.Create("   ");

        Assert.That(result.Value, Is.EqualTo(TagFailure.InvalidName));
    }

    [Test]
    public async Task SettingPortfoliosReplacesTheTagsPortfolios()
    {
        var (first, second, third) = await this.AddPortfolios();
        var tag = (TagItem)(await this.Create("Akcie")).Value!;

        await this.SetPortfolios(tag.Id, first, second);
        var result = await this.SetPortfolios(tag.Id, second, third);

        Assert.That(((TagItem)result.Value!).PortfolioIds, Is.EquivalentTo([second, third]));
    }

    [Test]
    public async Task AnUnknownPortfolioRejectsTheWholeChange()
    {
        var (first, _, _) = await this.AddPortfolios();
        var tag = (TagItem)(await this.Create("Akcie")).Value!;

        await this.SetPortfolios(tag.Id, first);
        var result = await this.SetPortfolios(tag.Id, Guid.CreateVersion7());
        var tags = await this.Run(static async service => await service.ListTags(CancellationToken.None));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value, Is.EqualTo(TagFailure.PortfolioNotFound));
            Assert.That(tags.Single().PortfolioIds, Is.EqualTo([first]), "nothing changed");
        }
    }

    [Test]
    public async Task DeletingATagKeepsItsPortfolios()
    {
        var (first, second, _) = await this.AddPortfolios();
        var tag = (TagItem)(await this.Create("Akcie")).Value!;
        await this.SetPortfolios(tag.Id, first, second);

        var failure = await this.Run(async service => await service.DeleteTag(tag.Id, CancellationToken.None));

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failure, Is.Null);
            Assert.That(await context.Portfolios.CountAsync(), Is.EqualTo(3));
            Assert.That(await context.PortfolioTags.CountAsync(), Is.Zero);
        }
    }

    [Test]
    public async Task DeletingAPortfolioDropsItFromItsTags()
    {
        var (first, second, _) = await this.AddPortfolios();
        var tag = (TagItem)(await this.Create("Akcie")).Value!;
        await this.SetPortfolios(tag.Id, first, second);

        await using (var context = TestDatabase.CreateContext(this.connectionString))
        {
            await context.Portfolios
                .Where(portfolio => portfolio.Id == first)
                .ExecuteDeleteAsync();
        }

        var tags = await this.Run(static async service => await service.ListTags(CancellationToken.None));

        Assert.That(tags.Single().PortfolioIds, Is.EqualTo([second]));
    }

    private async Task<(Guid First, Guid Second, Guid Third)> AddPortfolios()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var account = new Account { Platform = Platform.Portu, Name = "Main" };
        Portfolio[] portfolios = [new() { Account = account, Name = "A" }, new() { Account = account, Name = "B" }, new() { Account = account, Name = "C" }];

        context.Portfolios.AddRange(portfolios);
        await context.SaveChangesAsync();

        return (portfolios[0].Id, portfolios[1].Id, portfolios[2].Id);
    }

    private async Task<TagResult> Create(string name)
    {
        return await this.Run(async service => await service.CreateTag(new TagCreate { Name = name }, CancellationToken.None));
    }

    private async Task<TagResult> SetPortfolios(Guid tagId, params Guid[] portfolioIds)
    {
        return await this.Run(async service => await service.SetTagPortfolios(tagId, new TagPortfolios { PortfolioIds = portfolioIds }, CancellationToken.None));
    }

    private async Task<T> Run<T>(Func<ITagService, Task<T>> call)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await call(new TagService(context, NullLogger<TagService>.Instance));
    }
}
