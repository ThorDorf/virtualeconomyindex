using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

/// <summary>
/// What every section of the case page is built from (task WEB-027, convention W11). Section tasks implement
/// <c>IPageSection&lt;CasePageContext&gt;</c>.
/// </summary>
/// <param name="Container">The case page read model.</param>
/// <param name="Comparison">The marketplace comparison of the container's variant, or null when the container has no variant.</param>
/// <param name="Range">The chart range of the <c>range</c> parameter.</param>
/// <param name="VariantSlug">The slug of the container's variant, used for outbound marketplace links; null when it has none.</param>
/// <param name="ChangePercent24Hours">The change of the container's reference price in 24 hours, or null when it is not known.</param>
/// <param name="ChangePercent30Days">The change of the container's reference price in 30 days, or null when it is not known.</param>
public sealed record CasePageContext(
    ContainerPageReadModel Container,
    MarketplaceComparisonReadModel? Comparison,
    ChartRange Range,
    string? VariantSlug,
    decimal? ChangePercent24Hours = null,
    decimal? ChangePercent30Days = null);
