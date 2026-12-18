namespace VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

/// <summary>One row shown on a list page: its name and its path (the absolute URL is built by the node builder).</summary>
public sealed record ItemListEntry(string Name, string Path);
