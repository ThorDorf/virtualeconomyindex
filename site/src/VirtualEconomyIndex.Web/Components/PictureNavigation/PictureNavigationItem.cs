namespace VirtualEconomyIndex.Web.Components.PictureNavigation;

/// <summary>One category: its name, its address and the picture of a typical item (the catalogue's <c>icon_url</c>). <paramref name="Line"/> is drawn when there is no picture, for an index. <paramref name="Relation"/> is the <c>rel</c> value, such as "nofollow" for a filter.</summary>
public sealed record PictureNavigationItem(string Text, string Url, string? ImageKey, bool IsCurrent = false, IReadOnlyList<decimal>? Line = null, string? Relation = null);
