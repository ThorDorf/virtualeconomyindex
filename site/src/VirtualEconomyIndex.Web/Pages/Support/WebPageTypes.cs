namespace VirtualEconomyIndex.Web.Pages.Support;

/// <summary>
/// The page types of the table "Page types, cache policies and slots" in <c>docs/tasks/WEB-pages.md</c>, one constant per
/// row; each value equals its name. A page model passes one to <see cref="PublicPageModelExtensions.SetPageType"/>.
/// </summary>
public static class WebPageTypes
{
    public const string Home = "Home";
    public const string GameHub = "GameHub";
    public const string ItemList = "ItemList";
    public const string ContainerList = "ContainerList";
    public const string CollectionList = "CollectionList";
    public const string Movers = "Movers";
    public const string AllItems = "AllItems";
    public const string Item = "Item";
    public const string Variant = "Variant";
    public const string Case = "Case";
    public const string Collection = "Collection";
    public const string MarketplaceList = "MarketplaceList";
    public const string MarketplaceProfile = "MarketplaceProfile";
    public const string MarketplaceComparison = "MarketplaceComparison";
    public const string IndexList = "IndexList";
    public const string Index = "Index";
    public const string Statistics = "Statistics";
    public const string Release = "Release";
    public const string Article = "Article";
    public const string Glossary = "Glossary";
    public const string Methodology = "Methodology";
    public const string EditorialHub = "EditorialHub";
    public const string Author = "Author";
    public const string Company = "Company";
    public const string Legal = "Legal";
    public const string Pricing = "Pricing";
    public const string SearchResults = "SearchResults";

    /// <summary>Every page type, in the order of the table.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Home, GameHub, ItemList, ContainerList, CollectionList, Movers, AllItems, Item, Variant, Case, Collection,
        MarketplaceList, MarketplaceProfile, MarketplaceComparison, IndexList, Index, Statistics, Release, Article, Glossary,
        Methodology, EditorialHub, Author, Company, Legal, Pricing, SearchResults,
    ];
}
