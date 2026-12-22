#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Home;

/// <summary>The section <c>HomePage</c>: which items the home page may show as the most valuable.</summary>
public sealed class HomePageQueryOptions
{
    public const string SectionName = "HomePage";

    /// <summary>The <c>item_classes.class_key</c> values of those items.</summary>
    public string[] TopItemClassKeys { get; set; } = [];

    /// <summary>The marketplaces that must agree on the price of such an item.</summary>
    public int TopItemMinimumMarketplaces { get; set; } = 3;
}
