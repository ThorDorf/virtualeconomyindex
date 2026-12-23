namespace VirtualEconomyIndex.Web.Components.SiteHeader;

/// <summary>One primary navigation link of the header.</summary>
/// <param name="Text">The visible label.</param>
/// <param name="Path">The target path.</param>
/// <param name="IsCurrent">Whether the visitor is in this section (<c>aria-current="page"</c>).</param>
/// <param name="Icon">The icon in the bar at the foot of a phone; null for a link that is not in it.</param>
public sealed record SiteHeaderLink(string Text, string Path, bool IsCurrent, string? Icon = null);
