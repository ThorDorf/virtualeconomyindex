using VirtualEconomyIndex.Web.Components.MarketplaceComparisonTable;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Containers.Case;

/// <summary>The model of <c>_CasePageBody.cshtml</c>.</summary>
/// <param name="Context">What the page and its sections are built from.</param>
/// <param name="Sections">The rendered sections.</param>
/// <param name="Stage">The opening of the page: the case, its price and line, and what is inside on average.</param>
/// <param name="CheapestOffer">The first row of <paramref name="Offers"/>, or null.</param>
/// <param name="CheapestLink">The link of the button on the stage, or null without an offer.</param>
/// <param name="DataUpdatedAtUtc">When the newest number of the page was calculated.</param>
/// <param name="Offers">The rows of the marketplace comparison.</param>
/// <param name="AfterFeesMethodologyPath">The methodology page linked under the comparison.</param>
public sealed record CasePageBodyModel(
    CasePageContext Context,
    IReadOnlyList<RenderedPageSection> Sections,
    StageContent Stage,
    MarketplaceOffer? CheapestOffer,
    OutboundMarketplaceLink? CheapestLink,
    DateTime? DataUpdatedAtUtc,
    IReadOnlyList<MarketplaceOffer> Offers,
    string AfterFeesMethodologyPath)
{
    /// <summary>What the star puts on the watchlist.</summary>
    public string WatchPath => CasePageBodyBuilder.CasePath(Context.Container.Game.Slug, Context.Container.Container.Slug);
}
