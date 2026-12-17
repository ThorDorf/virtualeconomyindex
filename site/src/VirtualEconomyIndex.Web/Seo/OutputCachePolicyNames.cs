namespace VirtualEconomyIndex.Web.Seo;

/// <summary>
/// The ten named output cache policies of architecture section 3.3. Each value equals its name and is the key under
/// <c>Caching:Policies</c>. Release pages use <see cref="Editorial"/>.
/// </summary>
public static class OutputCachePolicyNames
{
    public const string Home = "Home";
    public const string GameHub = "GameHub";
    public const string ItemList = "ItemList";
    public const string ItemPage = "ItemPage";
    public const string Marketplace = "Marketplace";
    public const string Index = "Index";
    public const string Tool = "Tool";
    public const string Editorial = "Editorial";
    public const string Sitemap = "Sitemap";
    public const string ShareCard = "ShareCard";

    /// <summary>Every policy name, in the order of architecture section 3.3.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        Home, GameHub, ItemList, ItemPage, Marketplace, Index, Tool, Editorial, Sitemap, ShareCard,
    ];
}
