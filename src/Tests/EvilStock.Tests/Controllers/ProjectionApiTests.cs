using System.Net;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Controllers;

public class ProjectionApiTests
{
    private EvilStockHost host = null!;

    private HttpClient client = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var connectionString = await TestDatabase.CreateDatabase("projection_api");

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
    public async Task AFutureEndWithinThirtyYearsIsAnswered()
    {
        using var response = await this.client.GetAsync(Projection(Today().AddYears(30), "deposits=Trend"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase("deposits=Trend", TestName = "A projection without a model is answered")]
    [TestCase("deposits=Trend&model=History", TestName = "A projection from the history alone is answered")]
    [TestCase("deposits=Trend&model=Prior", TestName = "A projection from the prior alone is answered")]
    public async Task AProjectionOfEitherModelIsAnswered(string query)
    {
        using var response = await this.client.GetAsync(Projection(Today().AddYears(1), query));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    [TestCase(0, "deposits=Average", TestName = "An end today is a bad request")]
    [TestCase(-1, "deposits=Average", TestName = "An end in the past is a bad request")]
    [TestCase(1, "", TestName = "A missing deposit mode is a bad request")]
    [TestCase(1, "deposits=Average&model=Guess", TestName = "An unknown model is a bad request")]
    [TestCase(1, "deposits=Average&portfolioIds=0199a1b2-0000-7000-8000-000000000001&tagIds=0199a1b2-0000-7000-8000-000000000002", TestName = "Portfolios with tags are a bad request")]
    public async Task ARefusedRequestIsABadRequest(int months, string query)
    {
        using var response = await this.client.GetAsync(Projection(Today().AddMonths(months), query));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task AnEndMoreThanThirtyYearsAheadIsABadRequest()
    {
        using var response = await this.client.GetAsync(Projection(Today().AddYears(30).AddDays(1), "deposits=Average"));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    private static DateOnly Today()
    {
        return PragueCalendar.Today(TimeProvider.System);
    }

    private static Uri Projection(DateOnly to, string query)
    {
        return new Uri($"/api/projection?to={to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}&{query}", UriKind.Relative);
    }
}
