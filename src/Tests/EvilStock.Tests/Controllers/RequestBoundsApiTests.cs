using System.Net;
using System.Text;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Controllers;

public class RequestBoundsApiTests
{
    private EvilStockHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = await TestDatabase.CreateDatabase("request_bounds_api");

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
    public async Task APageOfTheTransactionsBeyondTheBoundIsABadRequest()
    {
        using var response = await this.client.GetAsync(new Uri("/api/transactions?page=2147483647", UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "a page beyond 100 000 would overflow its offset");
    }

    [Test]
    public async Task AnUndefinedTaxMethodIsABadRequest()
    {
        var setting = new
        {
            method = 99,
            incomeTaxRate = 15,
            socialRate = 0,
            socialBase = 0,
            healthRate = 0,
            healthBase = 0,
            aboveSocialMaximum = false,
        };

        using var response = await this.client.PutAsJsonAsync(new Uri($"/api/accounts/{Guid.CreateVersion7()}/share-tax-years/2025", UriKind.Relative), setting);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), "the database stores only a defined method");
    }

    [TestCase("\"Off,Blur\"", TestName = "A body with a list of enum names is a bad request")]
    [TestCase("1", TestName = "A body with the number of an enum is a bad request")]
    public async Task AnEnumOfABodyIsTheNameOfOneValue(string mode)
    {
        using var content = new StringContent($$"""{ "mode": {{mode}} }""", Encoding.UTF8, "application/json");
        using var response = await this.client.PutAsync(new Uri("/api/settings/privacy", UriKind.Relative), content);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task AnEnumOfABodyIsReadByItsName()
    {
        using var response = await this.client.PutAsJsonAsync(new Uri("/api/settings/privacy", UriKind.Relative), new { mode = "Blur" });

        Assert.That(response.IsSuccessStatusCode, Is.True, "the name of one value is accepted");
    }
}
