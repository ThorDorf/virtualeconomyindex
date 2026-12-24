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

    /// <summary>A case page while the case has no valuation: its title and description do not promise an expected value.</summary>
    CaseWithoutExpectedValue,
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
