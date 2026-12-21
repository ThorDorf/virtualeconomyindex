namespace VirtualEconomyIndex.Web.Components.Tabs;

/// <summary>One tab: a link to a URL of the page family. <paramref name="Current"/> marks the tab of the page being shown.</summary>
public sealed record TabItem(string Text, string Url, bool Current);
