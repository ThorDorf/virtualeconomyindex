namespace VirtualEconomyIndex.Web.Pages.AllItems.List;

/// <summary>One item on the wall.</summary>
/// <param name="Kind">The part of the name before its first bar, such as <c>AK-47</c>, or null.</param>
/// <param name="Name">The rest of the name.</param>
/// <param name="Url">The item page.</param>
/// <param name="ImageKey">The picture, or null: then the name takes its place.</param>
/// <param name="Tint">The value of <c>data-item-tint</c>.</param>
/// <param name="PriceText">The price as printed, or null without a price; without a unit that is a word of its own.</param>
/// <param name="PriceUnit">That word, such as <c>gp</c> or <c>coins</c>, which is printed smaller.</param>
public sealed record AllItemsTile(string? Kind, string Name, string Url, string? ImageKey, string Tint, string? PriceText, string? PriceUnit);
