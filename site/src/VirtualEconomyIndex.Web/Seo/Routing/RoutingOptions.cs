namespace VirtualEconomyIndex.Web.Seo.Routing;

/// <summary>The <c>Routing</c> configuration section; the default is the value of architecture section 3.1 rule 1.</summary>
public sealed class RoutingOptions
{
    public const string SectionName = "Routing";

    /// <summary>Seconds after which the cached game slugs are read again from the game list query.</summary>
    public int GameSlugCacheSeconds { get; set; } = 600;
}
