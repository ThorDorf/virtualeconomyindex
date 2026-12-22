#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Marketplaces;

/// <summary>Coverage of one game: variants with a current price on the marketplace, and all variants of the game.</summary>
public sealed record MarketplacePageCoverageReadModel(
    string GameSlug,
    string GameName,
    int PricedVariantCount,
    int VariantCount)
{
    /// <summary>When the newest of these prices was last seen.</summary>
    public DateTime? LastSeenAtUtc { get; init; }
}
