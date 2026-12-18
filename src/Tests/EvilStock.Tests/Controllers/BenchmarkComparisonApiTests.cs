using System.Net;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Controllers;

public class BenchmarkComparisonApiTests
{
    private EvilStockHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = await TestDatabase.CreateDatabase("benchmark_comparison_api");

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
    public async Task ThreeBenchmarksAreAnswered()
    {
        using var response = await this.client.GetAsync(Comparison("benchmarks=Sp500&benchmarks=Bitcoin&benchmarks=SavingsAccount"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase("benchmarks=Sp500&benchmarks=MsciWorld&benchmarks=MsciAcwi&benchmarks=Bitcoin", TestName = "Four benchmarks are a bad request")]
    [TestCase("benchmarks=Gold", TestName = "An unknown benchmark is a bad request")]
    [TestCase("to=2999-01-01", TestName = "An end after today is a bad request")]
    [TestCase("portfolioIds=0199a1b2-0000-7000-8000-000000000001&tagIds=0199a1b2-0000-7000-8000-000000000002", TestName = "Portfolios with tags are a bad request")]
    public async Task ARefusedRequestIsABadRequest(string query)
    {
        using var response = await this.client.GetAsync(Comparison(query));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private static Uri Comparison(string query)
    {
        return new Uri($"/api/benchmark-comparison?{query}", UriKind.Relative);
    }
}
