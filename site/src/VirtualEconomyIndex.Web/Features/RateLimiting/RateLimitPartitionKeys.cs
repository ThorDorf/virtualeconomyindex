using System.Net.Sockets;
using System.Security.Claims;

namespace VirtualEconomyIndex.Web.Features.RateLimiting;

/// <summary>
/// Partition keys of the limiters. The address is <c>HttpContext.Connection.RemoteIpAddress</c> after the forwarded
/// headers middleware of the host, which trusts <c>X-Forwarded-For</c> only from <c>ForwardedHeaders:KnownNetworks</c>
/// (the loopback address where the ASP.NET Core Module connects).
/// </summary>
public static class RateLimitPartitionKeys
{
    private const int NetworkBytes = 8;

    public const string UnknownAddress = "unknown-address";

    public static string ForAddress(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Connection.RemoteIpAddress?.ToString() ?? UnknownAddress;
    }

    /// <summary>The address, or the first 64 bits of an IPv6 address: one connection holds all addresses that share them.</summary>
    public static string ForNetwork(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Connection.RemoteIpAddress is { AddressFamily: AddressFamily.InterNetworkV6, IsIPv4MappedToIPv6: false } address
            ? Convert.ToHexStringLower(address.GetAddressBytes().AsSpan(0, NetworkBytes))
            : ForAddress(context);
    }

    /// <summary>The signed-in user's name identifier, otherwise the address.</summary>
    public static string ForUser(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var userIdentifier = context.User.Identity?.IsAuthenticated == true
            ? context.User.FindFirstValue(ClaimTypes.NameIdentifier)
            : null;
        return userIdentifier is null ? "address:" + ForAddress(context) : "user:" + userIdentifier;
    }
}
