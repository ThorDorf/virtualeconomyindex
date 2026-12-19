#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Content;

/// <summary>The two <c>Movers</c> minimums (architecture section 8) that decide which variants may appear among the movers.</summary>
public sealed class UpdatePageMoversOptions
{
    public const string SectionName = "Movers";

    public decimal MinimumPrice { get; set; }

    public int MinimumMarketplaces { get; set; }
}
