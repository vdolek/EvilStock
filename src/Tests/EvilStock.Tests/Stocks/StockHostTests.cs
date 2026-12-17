using System.Net;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Stocks;

public class StockHostTests
{
    [Test]
    public async Task TheSixtyFirstStockCallOfAMinuteFromOneClientIsRefused()
    {
        var connectionString = await TestDatabase.CreateDatabase("stock_rate_limit");
        await using var host = new EvilStockHost(connectionString);
        using var client = await host.CreateSignedInClient();
        var statuses = new List<HttpStatusCode>();

        // An invalid query never reaches Yahoo.
        for (var attempt = 0; attempt < 61; attempt++)
        {
            using var response = await client.GetAsync(new Uri("/api/stocks?query=x", UriKind.Relative));
            statuses.Add(response.StatusCode);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(statuses[59], Is.EqualTo(HttpStatusCode.BadRequest));
            Assert.That(statuses[60], Is.EqualTo(HttpStatusCode.TooManyRequests), "sixty stock calls a minute pass per client");
        }
    }
}
