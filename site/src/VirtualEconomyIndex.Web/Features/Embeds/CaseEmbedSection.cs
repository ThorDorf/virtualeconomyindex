using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Features.Embeds;

/// <summary>"Use this chart" on a case page.</summary>
public sealed class CaseEmbedSection(EmbedLinks links, EmbedCitation citation, IStringLocalizer<EmbedModule> text) : IPageSection<CasePageContext>
{
    public int Order => 1350;

    public string PartialPath => EmbedCitation.PartialPath;

    public ValueTask<object?> BuildModelAsync(CasePageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);
        var page = context.Container;
        if (!links.IsEnabled || page.IndexState == IndexState.Hidden || page.ReferencePrice is not { } price)
        {
            return ValueTask.FromResult<object?>(null);
        }

        var name = page.Container.Name;
        var frame = EmbedLinks.ItemFrame(page.Game.Slug, page.Container.Slug);
        var path = EmbedLinks.CasePath(page.Game.Slug, page.Container.Slug);
        return ValueTask.FromResult<object?>(new EmbedOfferModel(frame, links.Snippet(frame, path, text["GraphTitle", name].Value), citation.OfPrice(name, price, path)));
    }
}
