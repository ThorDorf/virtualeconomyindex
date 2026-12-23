using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Embeds;
using VirtualEconomyIndex.Web.Pages.Company.About;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Statistics.Topic;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Company.Press;

/// <summary>
/// <c>/press/</c> (task WEB-051): who we are, the figures of today, the charts, the logos and how to cite. The text is
/// <c>content/press/index.md</c>; the indexes and the logo files are printed by the page.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Editorial)]
public sealed class PressModel(
    IContentDocumentService contentDocumentService,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IIndexListQuery indexListQuery,
    IndexPageBodyBuilder indexText,
    StatisticsCardsBuilder cardsBuilder,
    IndexCloseStageBuilder indexStageBuilder,
    EmbedLinks embedLinks,
    IStringLocalizer<EmbedModule> embedText,
    IStringLocalizer<PressModel> text,
    IStringLocalizer<CompanyPageText> localizer)
    : CompanyPageModel(contentDocumentService, pagePatternBuilder, webPageNodeBuilder, localizer)
{
    public const string LogosAnchor = "logos";

    public StageContent Stage { get; private set; } = null!;

    /// <summary>The indexes, each with its line.</summary>
    public IReadOnlyList<ItemGraphTileContent> Indexes { get; private set; } = [];

    /// <summary>The statistics pages, each with its figure of today.</summary>
    public IReadOnlyList<StatisticsCard> Statistics { get; private set; } = [];

    /// <summary>The chart of the first index, for other sites to show; null while no index has a value.</summary>
    public EmbedOfferModel? ChartOffer { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var result = await LoadCompanyPageAsync(PressPaths.Press, cancellationToken);
        if (result is not PageResult)
        {
            return result;
        }

        Metadata.CacheTags.Add(CacheTags.PricesAll);
        var live = (await indexListQuery.GetAsync(cancellationToken)).Indexes
            .Where(index => index.CurrentValue is not null && indexText.UnitOf(index.Slug) == ChartUnit.IndexPoints)
            .ToList();
        Indexes = indexText.BuildTilesOf(live.Skip(1));
        Statistics = await cardsBuilder.BuildAsync(shownTopic: null, cancellationToken);
        var stage = indexStageBuilder.Build(live.Count == 0 ? null : live[0], Document.FrontMatter.Title, Trail)
            ?? new StageContent(Document.FrontMatter.Title, Trail: Trail);
        Stage = stage with { Lead = text["Lead"].Value, ActionText = text["LogosAction"].Value, ActionUrl = "#" + LogosAnchor };
        if (live.Count > 0 && embedLinks.IsEnabled)
        {
            var frame = EmbedLinks.IndexFrame(live[0].Slug);
            ChartOffer = new EmbedOfferModel(
                frame,
                embedLinks.Snippet(frame, IndexPageBodyBuilder.IndexPath(live[0].Slug), embedText["ChartTitle", live[0].Name].Value),
                Citation: null);
        }

        return Page();
    }
}
