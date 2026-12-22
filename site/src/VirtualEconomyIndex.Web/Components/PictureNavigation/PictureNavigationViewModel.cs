namespace VirtualEconomyIndex.Web.Components.PictureNavigation;

/// <summary>The data the picture navigation view prints.</summary>
public sealed record PictureNavigationViewModel(string Label, IReadOnlyList<PictureNavigationItem> Items);
