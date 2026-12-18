namespace VirtualEconomyIndex.Web.Components.Breadcrumb;

/// <summary>One entry as the view prints it: a link when <see cref="Url"/> is set and the entry is not current, otherwise text.</summary>
public sealed record BreadcrumbViewItem(string Text, string? Url, bool IsCurrent);
