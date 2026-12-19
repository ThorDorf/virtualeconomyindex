namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>An item link of the all-items sitemap: the display name and the item page's URL path.</summary>
public sealed record AllItemsPageItemReadModel(string Name, string UrlPath);
