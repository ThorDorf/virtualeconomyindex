namespace VirtualEconomyIndex.Web.Pages.Search.Results;

/// <summary>A result without a picture, such as an article or a price list.</summary>
public sealed record SearchTextLink(string Title, string TypeLabel, string Url);
