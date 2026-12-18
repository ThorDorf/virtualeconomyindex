namespace VirtualEconomyIndex.Web.Components.Breadcrumb;

/// <summary>The data the breadcrumb view prints.</summary>
public sealed record BreadcrumbViewModel(string NavigationLabel, IReadOnlyList<BreadcrumbViewItem> Items);
