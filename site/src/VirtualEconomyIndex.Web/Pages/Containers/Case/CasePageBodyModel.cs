using VirtualEconomyIndex.Web.Components.Badge;
using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

/// <summary>The model of <c>_CasePageBody.cshtml</c>.</summary>
public sealed record CasePageBodyModel(
    CasePageContext Context,
    IReadOnlyList<RenderedPageSection> Sections,
    string Heading,
    string ImageAlternativeText,
    bool HasCurrentPrice,
    decimal? PriceAmount,
    DateTimeOffset? PriceObservedAt,
    string? PriceSource,
    string? LastKnownPriceText,
    decimal? ExpectedValueAmount,
    DateTimeOffset? ExpectedValueCalculatedAt,
    string? ExpectedValueRatioText,
    string DropStatusText,
    BadgeVariant DropStatusVariant,
    DateTime? DataUpdatedAtUtc,
    string CalculatorPath,
    IReadOnlyList<MarketplaceOffer> Offers,
    string AfterFeesMethodologyPath,
    string ExpectedValueMethodologyPath);
