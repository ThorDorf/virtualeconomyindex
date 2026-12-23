using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>
/// "How we calculate this" (task WEB-023 step 3): one quiet line with one link, to the page on how the price comes about. The
/// other numbers of the page lead to their own pages. Only a published page is linked, so the link never answers 404.
/// </summary>
public sealed class MethodologyLinkSection(
    IContentDocumentService contentDocuments,
    IOptions<ItemsRelatedOptions> options,
    IStringLocalizer<MethodologyLinkSection> text) : IPageSection<ItemPageContext>
{
    public int Order => 1400;

    public string PartialPath => "~/Pages/Items/Related/_MethodologyLink.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        var gameSlug = context.Item.Game.Slug;
        var settings = options.Value;
        foreach (var path in new[]
                 {
                     settings.MethodologyArticles.GetValueOrDefault(gameSlug),
                     settings.MethodologyPathsOfGames.GetValueOrDefault(gameSlug) ?? settings.MethodologyPath,
                 })
        {
            if (!string.IsNullOrEmpty(path) && await contentDocuments.GetByUrlPathAsync(path, cancellationToken) is { } page)
            {
                return new MethodologyLinkModel(text["LinkText"].Value, page.UrlPath);
            }
        }

        return null;
    }
}
