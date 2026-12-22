namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>Tells a page whether another page is built yet, so that it prints no link that answers 404 (convention W3).</summary>
public static class PageRoutes
{
    public const string CaseList = "/{gameSlug:game}/cases/";

    /// <summary>The routes of the breadcrumb of an item, by the number of path segments: the game hub, the category list, the weapon list.</summary>
    private static readonly string[] ItemBreadcrumbRoutes =
    [
        "/{gameSlug:game}/",
        "/{gameSlug:game}/{categorySlug}/",
        "/{gameSlug:game}/{categorySlug}/{subcategorySlug}/",
    ];

    /// <summary>True when a page of this build has exactly this route template.</summary>
    public static bool HasPage(this EndpointDataSource endpoints, string routeTemplate)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        ArgumentNullException.ThrowIfNull(routeTemplate);

        return endpoints.Endpoints.OfType<RouteEndpoint>().Any(endpoint =>
            string.Equals(endpoint.RoutePattern.RawText?.Trim('/'), routeTemplate.Trim('/'), StringComparison.Ordinal));
    }

    /// <summary><paramref name="path"/> when the hub or list page of a breadcrumb entry is built; otherwise null.</summary>
    public static string? BreadcrumbPath(this EndpointDataSource endpoints, string? path)
    {
        var segmentCount = path?.Split('/', StringSplitOptions.RemoveEmptyEntries).Length ?? 0;
        return segmentCount >= 1 && segmentCount <= ItemBreadcrumbRoutes.Length && endpoints.HasPage(ItemBreadcrumbRoutes[segmentCount - 1])
            ? path
            : null;
    }
}
