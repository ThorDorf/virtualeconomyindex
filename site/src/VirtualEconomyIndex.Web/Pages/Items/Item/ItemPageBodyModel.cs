using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Components.VariantSelector;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Item;

/// <summary>The model of <c>_ItemPageBody.cshtml</c>, shared by the item page and the variant page.</summary>
public sealed record ItemPageBodyModel(
    ItemPageContext Context,
    IReadOnlyList<RenderedPageSection> Sections,
    string Heading,
    string ImageAlternativeText,
    RarityGrade? Rarity,
    bool HasCurrentPrice,
    decimal? HeadlineAmount,
    DateTimeOffset? HeadlineObservedAt,
    string? HeadlineSource,
    string? LastKnownPriceText,
    decimal? ChangePercent24Hours,
    decimal? ChangePercent7Days,
    string? CheapestMarketplaceName,
    decimal? CheapestPrice,
    DateTimeOffset? CheapestObservedAt,
    bool IsLowConfidence,
    DateTime? DataUpdatedAtUtc,
    OutboundMarketplaceLink? CheapestLink,
    IReadOnlyList<VariantCell> VariantCells,
    string? CurrentVariantUrl,
    string? ShownVariantUrl,
    string? ShownVariantLabel,
    IReadOnlyList<MarketplaceOffer> Offers,
    string AfterFeesMethodologyPath);
