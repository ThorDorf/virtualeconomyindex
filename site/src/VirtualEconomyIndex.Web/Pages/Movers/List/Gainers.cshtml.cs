using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;

namespace VirtualEconomyIndex.Web.Pages.Movers.List;

/// <summary><c>/{game}/movers/gainers/</c> (task WEB-032).</summary>
[OutputCache(PolicyName = OutputCachePolicyNames.ItemList)]
public sealed class GainersModel(
    IMoversQuery moversQuery,
    IPageIndexStateResolver indexStateResolver,
    IPagePatternBuilder pagePatternBuilder,
    IItemListNodeBuilder itemListNodeBuilder,
    IDisplayFormatter displayFormatter,
    IItemPictureColour pictureColour,
    IOptions<MoversListOptions> options,
    IStringLocalizer<MoversPageModelBase> text)
    : MoversPageModelBase(moversQuery, indexStateResolver, pagePatternBuilder, itemListNodeBuilder, displayFormatter, pictureColour, options, text)
{
    protected override MoversDirection Direction => MoversDirection.Gainers;
}
