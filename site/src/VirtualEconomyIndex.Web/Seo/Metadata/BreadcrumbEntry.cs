namespace VirtualEconomyIndex.Web.Seo.Metadata;

/// <summary>One crumb of a page's breadcrumb trail. <see cref="Path"/> is <see langword="null"/> for the last crumb (the current page).</summary>
public sealed record BreadcrumbEntry(string Text, string? Path);
