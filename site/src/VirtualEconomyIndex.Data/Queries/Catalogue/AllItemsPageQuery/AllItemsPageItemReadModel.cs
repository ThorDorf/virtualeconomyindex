namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One item of the page with every item: its name, page, picture and the reference price of its default variant, or null without one.</summary>
public sealed record AllItemsPageItemReadModel(string Name, string UrlPath, string? ImageSourceUrl, decimal? Price);
