using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using VirtualEconomyIndex.Data.Composition;

namespace VirtualEconomyIndex.Web.Tests.Seo.LaunchChecklist;

/// <summary>
/// Test-only stand-ins for the pages the checks request that do not exist yet: the Counter-Strike 2 game hub (task
/// WEB-017), the search results page (task WEB-043) and the list, collection, index and marketplace pages the sample
/// sitemap lists. Their order is the lowest, so a real page wins as soon as it is there.
/// </summary>
public sealed class LaunchCheckPagesStandInModule : IEndpointModule
{
    private static readonly string[] SitemapPathsWithoutPage =
    [
        "/cs2/collections/the-kilowatt-collection/",
        "/cs2/collections/the-phoenix-collection/",
        "/cs2/rifles/",
        "/cs2/rifles/ak-47/",
        "/indexes/cs2-100/",
        "/indexes/cs2-case-index/",
        "/marketplaces/bitskins/",
        "/marketplaces/skinport/",
        "/marketplaces/steam-community-market/",
        "/marketplaces/waxpeer/",
    ];

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        Map(endpoints, "/cs2/", "public, max-age=60");
        Map(endpoints, "/search/", "private, no-store");
        foreach (var path in SitemapPathsWithoutPage)
        {
            Map(endpoints, path, "public, max-age=60");
        }
    }

    private static void Map(IEndpointRouteBuilder endpoints, string path, string cacheControl)
    {
        endpoints.MapGet(path, (HttpContext context) =>
            {
                context.Response.Headers.CacheControl = cacheControl;
                return Results.Content(
                    $"<!DOCTYPE html><html><head><link rel=\"canonical\" href=\"https://virtualeconomyindex.com{path}\">"
                    + "<meta name=\"robots\" content=\"index, follow\"></head><body>stand-in</body></html>",
                    "text/html");
            })
            .Add(builder => ((RouteEndpointBuilder)builder).Order = int.MaxValue);
    }
}
