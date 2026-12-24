namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>One item of the page with every item.</summary>
/// <param name="Name">Its name.</param>
/// <param name="UrlPath">Its page.</param>
/// <param name="ImageSourceUrl">Its picture, or null.</param>
/// <param name="Price">The reference price of its default variant, or null without one.</param>
/// <param name="ChangePercent7Days">What that price did in the past seven days, or null when it is not known.</param>
/// <param name="CategoryPath">The path of its category, or null.</param>
public sealed record AllItemsPageItemReadModel(string Name, string UrlPath, string? ImageSourceUrl, decimal? Price, decimal? ChangePercent7Days, string? CategoryPath);
