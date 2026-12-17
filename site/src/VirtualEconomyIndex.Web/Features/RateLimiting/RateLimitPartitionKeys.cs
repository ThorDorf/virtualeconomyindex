using System.Security.Claims;

namespace VirtualEconomyIndex.Web.Features.RateLimiting;

/// <summary>
/// Partition keys of the limiters. The address is <c>HttpContext.Connection.RemoteIpAddress</c> after the forwarded
/// headers middleware of the host, which trusts <c>X-Forwarded-For</c> only from <c>ForwardedHeaders:KnownNetworks</c>
/// (the loopback address where the ASP.NET Core Module connects).
/// </summary>
public static class RateLimitPartitionKeys
{
    public const string UnknownAddress = "unknown-address";

    public static string ForAddress(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.Connection.RemoteIpAddress?.ToString() ?? UnknownAddress;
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
