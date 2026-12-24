#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
namespace VirtualEconomyIndex.Data.Queries.Pricing;

/// <summary>A marketplace of a price gap.</summary>
/// <param name="Slug">The slug of the marketplace.</param>
/// <param name="Name">Its name.</param>
/// <param name="IsBuyerFeeKnown">Whether what a buyer pays on top is confirmed.</param>
/// <param name="IsSellerFeeKnown">Whether what a seller pays is confirmed.</param>
/// <param name="CheapestCount">The compared items that cost least here.</param>
public sealed record PriceGapMarketplaceReadModel(string Slug, string Name, bool IsBuyerFeeKnown, bool IsSellerFeeKnown, int CheapestCount);
