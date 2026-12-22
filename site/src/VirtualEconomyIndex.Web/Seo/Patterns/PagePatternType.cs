namespace VirtualEconomyIndex.Web.Seo.Patterns;

/// <summary>The page types of playbook section 3.2 that have a generated title, description and heading pattern.</summary>
public enum PagePatternType
{
    GameHub,

    /// <summary>The hub of a game whose prices are in its own currency; so are the two types with the same ending.</summary>
    GameHubInGameCurrency,
    ItemList,
    ItemListInGameCurrency,
    Item,
    ItemInGameCurrency,
    Variant,
    Case,
    Collection,
    Movers,
    Marketplace,
    Comparison,
    Index,
    Statistics,
    Release,
    GlossaryTerm,
    Methodology,
}
