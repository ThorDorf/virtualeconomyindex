namespace VirtualEconomyIndex.Web.Components.Tabs;

/// <summary>The data the tabs view prints.</summary>
public sealed record TabsViewModel(string Label, IReadOnlyList<TabItem> Items);
