using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.GamesMenu;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Games.Markets;

/// <summary><c>/cs2/markets/</c>: the same item at different prices, and which marketplace is cheapest most often.</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class MarketsModel(
    MarketsReader reader,
    GameFaces gameFaces,
    IOutboundMarketplaceLinkBuilder linkBuilder,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IStringLocalizer<MarketsModel> text) : PublicPageModel
{
    public string SmallestPriceText => reader.SmallestPriceText;

    public IStringLocalizer<MarketsModel> Text => text;

    /// <summary>Null while there is no gap to show.</summary>
    public MarketsContent? Gaps { get; private set; }

    /// <summary>The gap that opens the page.</summary>
    public MarketGap? Lead { get; private set; }

    /// <summary>Where the opening item costs least.</summary>
    public OutboundMarketplaceLink? LeadLink { get; private set; }

    public string HubPath { get; private set; } = "/";

    public int LightHue { get; private set; } = GameFace.NeutralLightHue;

    public async Task<IActionResult> OnGetAsync(string gameSlug, CancellationToken cancellationToken)
    {
        if ((await reader.GetGamesAsync(cancellationToken)).FirstOrDefault(game => game.Slug == gameSlug) is not { } game)
        {
            return NotFound();
        }

        HubPath = GameHubPaths.Hub(gameSlug);
        LightHue = (await gameFaces.GetAsync(cancellationToken)).GetValueOrDefault(gameSlug)?.LightHue ?? GameFace.NeutralLightHue;
        Gaps = await reader.ReadAsync(gameSlug, cancellationToken);
        Lead = Gaps is null ? null : Gaps.Trades.Count > 0 ? Gaps.Trades[0] : Gaps.Differences[0];
        LeadLink = Lead is null ? null : linkBuilder.Build(Lead.LowMarketplaceSlug, Lead.ItemSlug, Lead.VariantSlug, AffiliatePlacement.Tool);

        this.SetPageType(WebPageTypes.ItemList);
        this.SetGame(gameSlug, game.GameIdentifier);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle", game.ShortName].Value);
        Metadata.Description = text["PageDescription", game.Name].Value;
        Metadata.CanonicalPath = MarketsPaths.Of(gameSlug);
        Metadata.IndexState = Gaps is null ? IndexState.NoIndex : IndexState.Indexable;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(game.Name, HubPath),
            new BreadcrumbEntry(text["LinkText"].Value, null),
        ];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
        Metadata.OpenGraph.Card = new PageShareCard(text["Heading"].Value, (Gaps?.Trades ?? []).Concat(Gaps?.Differences ?? []).Select(gap => new PageShareCardTile(gap.ImageKey, gap.Gap)));
        return Page();
    }

    /// <summary>"Skinport, Waxpeer and Market.CSGO".</summary>
    public string InWords(IReadOnlyList<string> names)
    {
        ArgumentNullException.ThrowIfNull(names);
        return names.Count < 2 ? string.Concat(names) : text["And", string.Join(", ", names.SkipLast(1)), names[^1]].Value;
    }
}
