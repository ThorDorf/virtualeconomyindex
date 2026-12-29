using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;
using VirtualEconomyIndex.Data.Queries.Catalogue;

namespace VirtualEconomyIndex.Web.Pages.Tools.Shared;

/// <summary>
/// What every tool page model needs from the container, bundled so that a tool page model takes one constructor
/// parameter for the foundations and its own services besides.
/// </summary>
public sealed class ToolPageContext(
    ToolCatalogue catalogue,
    IGameListQuery gameListQuery,
    IStringLocalizerFactory localizerFactory,
    IStringLocalizer<ToolShared> sharedLocalizer,
    IWebPageNodeBuilder webPageNodeBuilder,
    ToolCards cards,
    ToolShopFinder shops)
{
    public ToolCatalogue Catalogue { get; } = catalogue;

    public IGameListQuery GameListQuery { get; } = gameListQuery;

    public IStringLocalizerFactory LocalizerFactory { get; } = localizerFactory;

    public IStringLocalizer<ToolShared> SharedLocalizer { get; } = sharedLocalizer;

    public IWebPageNodeBuilder WebPageNodeBuilder { get; } = webPageNodeBuilder;

    public ToolCards Cards { get; } = cards;

    public ToolShopFinder Shops { get; } = shops;
}
