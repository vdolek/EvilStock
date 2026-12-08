using System.Net;
using System.Net.Sockets;

namespace EvilBrains.EvilStock.Host;

internal static class ClientPartition
{
    /// <summary>
    /// The rate-limit partition of a client: its IPv4 address, or the /64 network of its IPv6 address, which one
    /// client holds whole.
    /// </summary>
    public static string Of(IPAddress? address)
    {
        if (address is null)
            return "unknown";

        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
            return address.ToString();

        var bytes = address.GetAddressBytes();
        bytes.AsSpan(8).Clear();

        return string.Create(CultureInfo.InvariantCulture, $"{new IPAddress(bytes)}/64");
    }
}
