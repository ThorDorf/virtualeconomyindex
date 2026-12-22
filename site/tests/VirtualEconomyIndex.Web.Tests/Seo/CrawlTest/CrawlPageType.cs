namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlTest;

/// <summary>The page types of the URL scheme (section 5 of <c>docs/01-decisions.md</c>) that the crawl test tells apart.</summary>
public enum CrawlPageType
{
    Home,
    GameHub,
    ItemList,
    Item,
    Variant,
    Case,
    Collection,
    Movers,
    Release,
    Tool,
    Marketplace,
    Comparison,
    Index,
    Statistics,
    Article,
    GlossaryTerm,
    Methodology,
    AllItems,

    /// <summary>A list hub, such as <c>/cs2/cases/</c>.</summary>
    Hub,
    Company,
    Legal,
    Other,
}
