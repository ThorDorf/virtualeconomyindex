namespace VirtualEconomyIndex.Web.Seo.Routing;

/// <summary>The <c>Routing</c> configuration section.</summary>
public sealed class RoutingOptions
{
    public const string SectionName = "Routing";

    /// <summary>Seconds after which the cached game slugs are read again from the game list query. Short, so that a newly released game answers within a minute.</summary>
    public int GameSlugCacheSeconds { get; set; } = 60;
}
