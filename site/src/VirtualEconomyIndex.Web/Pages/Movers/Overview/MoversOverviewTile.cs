namespace VirtualEconomyIndex.Web.Pages.Movers.Overview;

/// <summary>One item that moved.</summary>
/// <param name="Kind">The quiet line: the part of the name before its first bar and the variant, such as "AK-47, Field-Tested", or null.</param>
/// <param name="Name">The rest of the name.</param>
/// <param name="Url">The page of the item.</param>
/// <param name="ImageKey">The picture, or null.</param>
/// <param name="Tint">The value of <c>data-item-tint</c>.</param>
/// <param name="HasRisen">Whether the arrow points up.</param>
/// <param name="ChangeText">The change with its sign.</param>
/// <param name="PriceText">The price now.</param>
public sealed record MoversOverviewTile(string? Kind, string Name, string Url, string? ImageKey, string Tint, bool HasRisen, string ChangeText, string PriceText);
