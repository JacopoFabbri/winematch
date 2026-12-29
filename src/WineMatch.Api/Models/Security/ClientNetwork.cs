using System.Net;
using System.Net.Sockets;

namespace WineMatch.Api.Models.Security;

/// <summary>
/// The network a request comes from: the IPv4 address or the IPv6 /64. A single IPv6 client owns a whole /64, so
/// counting its addresses one by one would let it avoid every limit.
/// </summary>
internal sealed record ClientNetwork(string Key)
{
    private const int Ipv6PrefixBytes = 8;
    private const string UnknownKey = "unknown";

    public static ClientNetwork From(IPAddress? address)
    {
        if (address is null)
        {
            return new ClientNetwork(UnknownKey);
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (address.AddressFamily != AddressFamily.InterNetworkV6)
        {
            return new ClientNetwork(address.ToString());
        }

        var bytes = address.GetAddressBytes();
        Array.Clear(bytes, Ipv6PrefixBytes, bytes.Length - Ipv6PrefixBytes);
        return new ClientNetwork(new IPAddress(bytes) + "/64");
    }
}
