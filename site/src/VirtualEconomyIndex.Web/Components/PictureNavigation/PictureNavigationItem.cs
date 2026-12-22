namespace VirtualEconomyIndex.Web.Components.PictureNavigation;

/// <summary>One category: its name, its address and the picture of a typical item (the catalogue's <c>icon_url</c>).</summary>
public sealed record PictureNavigationItem(string Text, string Url, string? ImageKey, bool IsCurrent = false);
