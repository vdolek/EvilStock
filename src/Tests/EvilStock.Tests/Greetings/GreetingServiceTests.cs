using EvilBrains.EvilStock.Api.Contract.Greetings;
using EvilBrains.EvilStock.Business.Greetings;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Greetings;

public class GreetingServiceTests
{
    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("greeting_service");
    }

    [SetUp]
    public async Task ClearGreetings()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Greetings.ExecuteDeleteAsync();
    }

    [Test]
    public async Task CreateWritesTheRow()
    {
        var result = await this.Create("  Ahoj  ");

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var row = await context.Greetings.SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value, Is.TypeOf<GreetingItem>());
            Assert.That(row.Text, Is.EqualTo("Ahoj"), "the stored text is trimmed");
            Assert.That(row.Id.Version, Is.EqualTo(7), "keys are time-ordered UUIDv7");
            Assert.That(row.Created, Is.Not.Default, "the database stamps the creation time");
            Assert.That(result.Value, Is.EqualTo(new GreetingItem { Id = row.Id, Text = row.Text, Created = row.Created }), "the answer is the stored row");
        }
    }

    [Test]
    public async Task CreateRejectsAWhitespaceText()
    {
        var result = await this.Create("   ");

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value, Is.EqualTo(GreetingCreateFailure.InvalidText));
            Assert.That(await context.Greetings.AnyAsync(), Is.False, "a rejected greeting writes nothing");
        }
    }

    [Test]
    public async Task ListIsNewestFirst()
    {
        await this.Create("first");
        await this.Create("second");
        await this.Create("third");

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var items = await new GreetingService(context, NullLogger<GreetingService>.Instance).ListGreetings(CancellationToken.None);

        Assert.That(items.Select(static item => item.Text), Is.EqualTo(["third", "second", "first"]));
    }

    private async Task<GreetingCreateResult> Create(string text)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var service = new GreetingService(context, NullLogger<GreetingService>.Instance);

        return await service.CreateGreeting(new GreetingCreate { Text = text }, CancellationToken.None);
    }
}
