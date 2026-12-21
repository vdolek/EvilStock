using System.Diagnostics;
using EvilBrains.EvilStock.Host;

namespace EvilBrains.EvilStock.Tests.Hosting;

public class OutgoingRequestSpansTests
{
    [Test]
    public void ASpanOfAWalletSourceKeepsNoAddressOrKey()
    {
        using var wallet = Request("GET", "https://blockstream.info/api/address/bc1qcr8te4kr609gcawutmrza0j4xv80jy8z306fyu/txs/chain/4a5e1e4baab89f3a32518a88c31bc87f618f76673e2cc77ab2127b7afdeda33b");
        using var node = Request("POST", "https://bsc-mainnet.nodereal.io/v1/chain");
        using var ethereum = Request("POST", "https://eth-mainnet.nodereal.io/v1/chain");
        using var price = Request("GET", "https://api.cnb.cz/cnbapi/exrates/daily-year?year=2026&lang=EN");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(wallet.DisplayName, Is.EqualTo("GET blockstream.info/api/address/…/txs/chain/…"), "a trace never holds an address");
            Assert.That(wallet.GetTagItem("url.full"), Is.EqualTo("https://blockstream.info/"), "a trace never holds an address");
            Assert.That(node.DisplayName, Is.EqualTo("POST bsc-mainnet.nodereal.io/v1/…"), "a trace never holds a key");
            Assert.That(node.GetTagItem("url.full"), Is.EqualTo("https://bsc-mainnet.nodereal.io/"), "a trace never holds a key");
            Assert.That(ethereum.DisplayName, Is.EqualTo("POST eth-mainnet.nodereal.io/v1/…"), "a trace never holds a key");
            Assert.That(price.DisplayName, Is.EqualTo("GET api.cnb.cz/cnbapi/exrates/daily-year"));
            Assert.That(price.GetTagItem("url.full"), Is.EqualTo("https://api.cnb.cz/cnbapi/exrates/daily-year?year=2026&lang=EN"));
        }
    }

    private static Activity Request(string method, string url)
    {
        var activity = new Activity("System.Net.Http.HttpRequestOut") { DisplayName = method };

        activity.SetTag("http.request.method", method);
        activity.SetTag("server.address", new Uri(url).Host);
        activity.SetTag("url.full", url);
        new OutgoingRequestSpans().OnEnd(activity);

        return activity;
    }
}
