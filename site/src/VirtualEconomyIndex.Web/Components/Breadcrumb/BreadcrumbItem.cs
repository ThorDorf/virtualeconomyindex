namespace VirtualEconomyIndex.Web.Components.Breadcrumb;

/// <summary>One entry of the trail. <paramref name="Url"/> is ignored for the last entry, which is always text.</summary>
public sealed record BreadcrumbItem(string Text, string? Url);
