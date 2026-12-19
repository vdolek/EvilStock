using System.Net;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.Prices;

public class PriceDownloadHostTests
{
    [Test]
    public async Task TheSixthPriceDownloadAskedForInTenMinutesFromOneClientIsRefused()
    {
        var connectionString = await TestDatabase.CreateDatabase("price_download_rate_limit");
        await using var host = new EvilStockHost(connectionString);
        using var client = host.CreateBrowserClient();
        var statuses = new List<HttpStatusCode>();

        // Signed out, so no download runs; the window counts ahead of the sign-in.
        for (var attempt = 0; attempt < 6; attempt++)
        {
            using var response = await client.PostAsync(new Uri("/api/price-downloads", UriKind.Relative), content: null);
            statuses.Add(response.StatusCode);
        }

        using (Assert.EnterMultipleScope())
        {
            Assert.That(statuses[4], Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(statuses[5], Is.EqualTo(HttpStatusCode.TooManyRequests), "five price downloads in ten minutes pass per client");
        }
    }
}
