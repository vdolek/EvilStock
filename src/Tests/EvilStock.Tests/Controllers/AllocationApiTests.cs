using System.Net;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Controllers;

public class AllocationApiTests
{
    private EvilStockHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = await TestDatabase.CreateDatabase("allocation_api");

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
    public async Task ADimensionIsAnswered()
    {
        using var response = await this.client.GetAsync(new Uri("/api/allocation?by=Asset", UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase("", TestName = "A missing dimension is a bad request")]
    [TestCase("by=0", TestName = "A dimension by its number is a bad request")]
    [TestCase("by=Kind,Platform", TestName = "A list of dimensions is a bad request")]
    [TestCase("by=Kind&from=2026-01-02&to=2026-01-01", TestName = "An allocation from after its to is a bad request")]
    [TestCase("by=Kind&portfolioIds=0199a1b2-0000-7000-8000-000000000001&tagIds=0199a1b2-0000-7000-8000-000000000002", TestName = "An allocation of portfolios with tags is a bad request")]
    public async Task ARefusedRequestIsABadRequest(string query)
    {
        using var response = await this.client.GetAsync(new Uri("/api/allocation?" + query, UriKind.Relative));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }
}
