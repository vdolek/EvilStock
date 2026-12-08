using System.Net;
using System.Text.Json;
using EvilBrains.EvilStock.Api.Contract.Greetings;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Controllers;

public class GreetingsApiTests
{
    private static readonly Uri Greetings = new("/api/greetings", UriKind.Relative);

    private EvilStockHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        // An empty database: the host migrates it on startup.
        var connectionString = await TestDatabase.CreateDatabase("greetings_api");

        this.host = new EvilStockHost(connectionString);
        this.client = await this.host.CreateSignedInClient();
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        this.client.Dispose();
        await this.host.DisposeAsync();
    }

    [TestCase("")]
    [TestCase("   ")]
    public async Task AnInvalidTextIsAValidationProblem(string text)
    {
        using var response = await this.client.PostAsJsonAsync(Greetings, new { text });

        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(response.Content.Headers.ContentType?.MediaType, Is.EqualTo("application/problem+json"));
            Assert.That(
                body.RootElement
                    .GetProperty("errors")
                    .TryGetProperty("Text", out _),
                "the problem names the invalid field");
        }
    }

    [Test]
    public async Task ACreatedGreetingIsListed()
    {
        using var created = await this.client.PostAsJsonAsync(Greetings, new GreetingCreate { Text = "Ahoj" });

        var item = await created.Content.ReadFromJsonAsync<GreetingItem>();
        var items = await this.client.GetFromJsonAsync<List<GreetingItem>>(Greetings);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(item?.Text, Is.EqualTo("Ahoj"));
            Assert.That(items, Does.Contain(item));
        }
    }
}
