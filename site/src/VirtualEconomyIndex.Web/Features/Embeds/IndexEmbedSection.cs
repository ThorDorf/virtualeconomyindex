using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>"Use this chart" on an index page, right below the sentence to quote.</summary>
public sealed class IndexEmbedSection(EmbedLinks links, IStringLocalizer<EmbedModule> text) : IPageSection<IndexPageContext>
{
    public int Order => 700;

    public string PartialPath => EmbedCitation.PartialPath;

    public ValueTask<object?> BuildModelAsync(IndexPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var page = context.Index;
        if (!links.IsEnabled || page.IndexState == IndexState.Hidden || page.Index.CurrentValue is null)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var frame = EmbedLinks.IndexFrame(page.Index.Slug);
        return ValueTask.FromResult<object?>(new EmbedOfferModel(
            frame,
            links.Snippet(frame, IndexPageBodyBuilder.IndexPath(page.Index.Slug), text["ChartTitle", page.Index.Name].Value),
            Citation: null));
    }
}
