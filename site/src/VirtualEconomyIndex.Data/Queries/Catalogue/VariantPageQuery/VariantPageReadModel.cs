#pragma warning disable IDE0130 // The namespace is the project name plus the area folder (conventions of workstream DAT).
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Data.Queries.Catalogue;

/// <summary>The variant page (data model section 7, row <c>VariantPage</c>).</summary>
/// <param name="Game">The game.</param>
/// <param name="Item">The item the variant belongs to.</param>
/// <param name="Variant">The variant itself.</param>
/// <param name="IndexState">The stored state of the page of page type <c>Variant</c>; <c>Hidden</c> when the page has no row.</param>
/// <param name="ReferencePrice">The reference price, or <c>null</c> when the variant has none.</param>
/// <param name="SpreadPercent">The spread in percent, when it can be calculated.</param>
/// <param name="LiquidityScore">The liquidity score, when it can be calculated.</param>
/// <param name="ChangePercent24Hours">The 24 hour change in percent.</param>
/// <param name="ChangePercent7Days">The 7 day change in percent.</param>
/// <param name="ChangePercent30Days">The 30 day change in percent.</param>
/// <param name="Marketplaces">The rows of <see cref="IMarketplaceComparisonQuery"/> for this variant, cheapest total buyer price first.</param>
/// <param name="Statistics">One entry for each of 7, 30, 90 and 365 days.</param>
public sealed record VariantPageReadModel(
    VariantPageGameReadModel Game,
    VariantPageItemReadModel Item,
    VariantPageVariantReadModel Variant,
    IndexState IndexState,
    PriceReadModel? ReferencePrice,
    decimal? SpreadPercent,
    int? LiquidityScore,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    decimal? ChangePercent30Days,
    IReadOnlyList<MarketplaceComparisonRowReadModel> Marketplaces,
    IReadOnlyList<VariantPageStatisticsReadModel> Statistics);
