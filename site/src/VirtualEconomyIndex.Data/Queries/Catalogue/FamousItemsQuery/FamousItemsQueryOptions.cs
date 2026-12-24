#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The section <c>FamousItems</c>.</summary>
public sealed class FamousItemsQueryOptions
{
    public const string SectionName = "FamousItems";

    /// <summary>The slugs of the items, by game slug.</summary>
    public Dictionary<string, string[]> ItemSlugs { get; } = new(StringComparer.Ordinal);
}
