namespace VirtualEconomyIndex.Web.Seo.Patterns;

/// <summary>The page types of playbook section 3.2 that have a generated title, description and heading pattern.</summary>
public enum PagePatternType
{
    GameHub,
    ItemList,
    Item,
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
