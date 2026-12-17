using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Composition;
using VirtualEconomyIndex.Web.Seo.Caching.Policies;

namespace VirtualEconomyIndex.Web.Seo.Robots;

/// <summary>Maps <c>GET /robots.txt</c>, cached with the <c>Sitemap</c> output cache policy (architecture section 3.3).</summary>
public sealed class RobotsEndpointModule : IEndpointModule
{
    public const string Path = "/robots.txt";
    public const string ContentType = "text/plain; charset=utf-8";

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);

        endpoints
            .MapGet(Path, (RobotsFileWriter writer, IOptions<CachingOptions> caching, HttpContext context) =>
            {
                var maximumAgeSeconds = caching.Value.Policies[OutputCachePolicyNames.Sitemap].BrowserMaximumAgeSeconds;
                context.Response.Headers.CacheControl = $"public, max-age={maximumAgeSeconds}";
                return Results.Text(writer.Write(), ContentType);
            })
            .CacheOutput(OutputCachePolicyNames.Sitemap)
            .WithDisplayName("robots.txt");
    }
}
