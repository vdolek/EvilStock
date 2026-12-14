using System.Diagnostics;
using EvilBrains.EvilStock.Host;

namespace EvilBrains.EvilStock.Tests.Hosting;

public class WalletRequestRedactionTests
{
    [Test]
    public void ASpanOfAWalletSourceKeepsNoPath()
    {
        using var wallet = Request("blockstream.info", "https://blockstream.info/api/address/bc1qcr8te4kr609gcawutmrza0j4xv80jy8z306fyu");
        using var node = Request("bsc-mainnet.nodereal.io", "https://bsc-mainnet.nodereal.io/v1/testkey123");
        using var price = Request("api.cnb.cz", "https://api.cnb.cz/cnbapi/exrates/daily");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(wallet.GetTagItem("url.full"), Is.EqualTo("https://blockstream.info/"), "a trace never holds an address");
            Assert.That(node.GetTagItem("url.full"), Is.EqualTo("https://bsc-mainnet.nodereal.io/"), "a trace never holds a key");
            Assert.That(price.GetTagItem("url.full"), Is.EqualTo("https://api.cnb.cz/cnbapi/exrates/daily"));
        }
    }

    private static Activity Request(string host, string url)
    {
        var activity = new Activity("System.Net.Http.HttpRequestOut");

        activity.SetTag("server.address", host);
        activity.SetTag("url.full", url);
        new WalletRequestRedaction().OnEnd(activity);

        return activity;
    }
}
