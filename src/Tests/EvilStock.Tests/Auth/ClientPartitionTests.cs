using EvilBrains.EvilStock.Business.Auth;

namespace EvilBrains.EvilStock.Tests.Auth;

public class ClientPartitionTests
{
    [TestCase("192.0.2.1", "192.0.2.1")]
    [TestCase("::ffff:192.0.2.1", "192.0.2.1")]
    [TestCase("2001:db8:1:2:aaaa:bbbb:cccc:dddd", "2001:db8:1:2::/64")]
    [TestCase("2001:db8:1:2::1", "2001:db8:1:2::/64")]
    [TestCase(null, "unknown")]
    [TestCase("not an address", "unknown")]
    public void AClientIsItsIPv4AddressOrItsIPv6Network(string? address, string partition)
    {
        Assert.That(ClientPartition.Of(address), Is.EqualTo(partition));
    }
}
