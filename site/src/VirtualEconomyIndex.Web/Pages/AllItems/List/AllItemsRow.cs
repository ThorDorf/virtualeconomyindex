namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>One item in the list.</summary>
/// <param name="Name">Its name as people say it: <c>AK-47 Redline</c>.</param>
/// <param name="Detail">Its kind, such as <c>Rifles</c>, or null.</param>
/// <param name="Url">The item page.</param>
/// <param name="ImageKey">The picture, or null.</param>
/// <param name="PriceText">The price as printed, or null without a price.</param>
/// <param name="ChangePercent">What the price did this week, or null.</param>
public sealed record AllItemsRow(string Name, string? Detail, string Url, string? ImageKey, string? PriceText, decimal? ChangePercent);
