using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Controllers;

public class InvestmentsApiTests
{
    private static readonly Uri Accounts = new("/api/accounts", UriKind.Relative);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private EvilStockHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = await TestDatabase.CreateDatabase("investments_api");

        this.host = new EvilStockHost(connectionString);
        this.client = await this.host.CreateSignedInClient();
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        this.client.Dispose();
        await this.host.DisposeAsync();
    }

    [Test]
    public async Task ACreatedAccountIsListedAndItsNameTakenOnThePlatform()
    {
        using var created = await this.client.PostAsJsonAsync(Accounts, new { platform = "Portu", name = "Main" });
        using var duplicate = await this.client.PostAsJsonAsync(Accounts, new { platform = "Portu", name = "Main" });

        var item = await created.Content.ReadFromJsonAsync<AccountItem>(Json);
        var items = await this.client.GetFromJsonAsync<List<AccountItem>>(Accounts, Json);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.StatusCode, Is.EqualTo(HttpStatusCode.Created));
            Assert.That(items?.Select(static account => account.Id), Does.Contain(item?.Id));
            Assert.That(duplicate.StatusCode, Is.EqualTo(HttpStatusCode.Conflict));
        }
    }

    [TestCase("""{ "platform": 99, "name": "Main" }""")]
    [TestCase("""{ "platform": "Portu", "name": "   " }""")]
    [TestCase("""{ "name": "Main" }""")]
    public async Task AnInvalidAccountIsABadRequest(string json)
    {
        using var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
        using var response = await this.client.PostAsync(Accounts, content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [TestCase("from=2026-01-06&to=2026-01-05")]
    [TestCase("from=0001-01-01")]
    [TestCase("to=9999-12-31")]
    public async Task AHistoryOutsideItsRangeIsABadRequest(string query)
    {
        using var response = await this.client.GetAsync(new Uri("/api/investment-history?" + query, UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
