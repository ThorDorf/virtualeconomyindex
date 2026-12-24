using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Api.Keys;

namespace VirtualEconomyIndex.Api.Composition;

/// <summary>
/// The request limit without a key: a fixed window per address. With a key it is a limit per minute; the limit per day is kept by
/// <see cref="ApiUsageCounters"/>. An answer from the cache counts too. The site's own limit for all requests applies beside it.
/// </summary>
public sealed class ApiRateLimiterPolicy(IOptions<ApiOptions> options, IOptions<ApiKeyOptions> keyOptions) : IRateLimiterPolicy<string>
{
    public const string Name = "PublicApi";

    private const string UnknownAddress = "unknown-address";
    private const int NetworkPrefixBytes = 8;

    public Func<OnRejectedContext, CancellationToken, ValueTask> OnRejected { get; } = RejectAsync;

    public RateLimitPartition<string> GetPartition(HttpContext httpContext)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        if (ApiKeyMiddleware.Ticket(httpContext)?.Key is { } key)
        {
            return RateLimitPartition.GetFixedWindowLimiter(string.Create(CultureInfo.InvariantCulture, $"key:{key}"), _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = keyOptions.Value.RequestsPerMinute,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            });
        }

        return RateLimitPartition.GetFixedWindowLimiter(PartitionKey(httpContext.Connection.RemoteIpAddress), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = options.Value.RequestsPerWindow,
            Window = TimeSpan.FromSeconds(options.Value.WindowSeconds),
            QueueLimit = 0,
        });
    }

    /// <summary>One visitor owns a whole /64 network of version 6 addresses, so the network counts, not the address.</summary>
    internal static string PartitionKey(IPAddress? address)
    {
        if (address is null)
        {
            return UnknownAddress;
        }

        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes(), 0, NetworkPrefixBytes)
            : address.ToString();
    }

    private static async ValueTask RejectAsync(OnRejectedContext context, CancellationToken cancellationToken)
    {
        if (ApiKeyMiddleware.Ticket(context.HttpContext) is { } ticket)
        {
            context.HttpContext.RequestServices.GetRequiredService<ApiUsageCounters>().Refuse(ticket);
        }

        var retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait) ? Math.Max(1, (long)Math.Ceiling(wait.TotalSeconds)) : 1;
        await ApiRefusal.WriteAsync(
            context.HttpContext,
            StatusCodes.Status429TooManyRequests,
            $"The request limit is reached. Try again in {retryAfter.ToString(CultureInfo.InvariantCulture)} seconds.",
            retryAfter);
    }
}
