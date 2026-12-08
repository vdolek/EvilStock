using System.Net;
using System.Net.Sockets;

namespace EvilBrains.EvilStock.Business.Auth;

public static class ClientPartition
{
    /// <summary>
    /// The client a limit counts: its IPv4 address, or the /64 network of its IPv6 address, which one client holds
    /// whole.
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

    public static string Of(string? address)
    {
        return Of(IPAddress.TryParse(address, out var parsed) ? parsed : null);
    }
}
