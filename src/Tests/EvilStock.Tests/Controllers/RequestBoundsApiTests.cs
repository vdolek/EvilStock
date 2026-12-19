using System.Net;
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
}
