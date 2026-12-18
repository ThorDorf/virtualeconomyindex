using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Seo.IndexNow;

/// <summary>Maps <c>GET /{key}.txt</c>, which proves ownership of the host to IndexNow (playbook section 4.8).</summary>
public sealed class IndexNowKeyEndpointModule : IEndpointModule
{
    public const string ContentType = "text/plain; charset=utf-8";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints
            .MapGet("/{keyFile:regex(^[0-9a-f]{{32}}\\.txt$)}", (string keyFile, IOptionsMonitor<IndexNowOptions> options) =>
            {
                var current = options.CurrentValue;
                var matches = current.Enabled
                    && string.Equals(keyFile, current.Key + ".txt", StringComparison.Ordinal);
                return matches ? Results.Text(current.Key, ContentType) : Results.NotFound();
            })
            .WithDisplayName("IndexNow key file");
    }
}
