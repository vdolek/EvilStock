using System.Net;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;

namespace EvilBrains.EvilStock.Tests.SourceKeys;

public class SourceKeyHostTests
{
    [Test]
    public async Task TheEleventhKeyWriteOfAMinuteFromOneClientIsRefused()
    {
        var connectionString = await TestDatabase.CreateDatabase("source_key_rate_limit");
        await using var host = new EvilStockHost(connectionString);
        using var client = await host.CreateSignedInClient();
        var statuses = new List<HttpStatusCode>();

        for (var attempt = 0; attempt < 11; attempt++)
        {
            using var response = await client.DeleteAsync(new Uri("/api/source-keys/NodeReal", UriKind.Relative));
            statuses.Add(response.StatusCode);
        }

        using var list = await client.GetAsync(new Uri("/api/source-keys", UriKind.Relative));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(statuses[9], Is.EqualTo(HttpStatusCode.NotFound));
            Assert.That(statuses[10], Is.EqualTo(HttpStatusCode.TooManyRequests), "ten key writes a minute pass per client");
            Assert.That(list.StatusCode, Is.EqualTo(HttpStatusCode.OK), "a read is not limited");
        }
    }
}
