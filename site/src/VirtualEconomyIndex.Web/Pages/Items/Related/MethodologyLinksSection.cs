using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Support;

namespace VirtualEconomyIndex.Web.Pages.Items.Related;

/// <summary>
/// "How we calculate this" (task WEB-023 step 3): the methodology pages of the numbers on the page. Only published pages are
/// linked, so no link answers 404.
/// </summary>
public sealed class MethodologyLinksSection(
    IContentDocumentService contentDocuments,
    IOptions<ItemsRelatedOptions> options,
    IStringLocalizer<MethodologyLinksSection> text) : IPageSection<ItemPageContext>
{
    public int Order => 1400;

    public string PartialPath => "~/Pages/Items/Related/_MethodologyLinks.cshtml";

    public async ValueTask<object?> BuildModelAsync(ItemPageContext context, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (options.Value.MethodologyArticles.TryGetValue(context.Item.Game.Slug, out var articlePath)
            && await contentDocuments.GetByUrlPathAsync(articlePath, cancellationToken) is { } article)
        {
            return new MethodologyLinksModel(text["Heading"].Value, [new MethodologyLink(article.FrontMatter.Title, article.UrlPath)]);
        }

        var published = await contentDocuments.ListAsync(ContentType.Methodology, 1, cancellationToken);
        var links = (options.Value.MethodologyPathsOfGames.GetValueOrDefault(context.Item.Game.Slug) ?? options.Value.MethodologyPaths)
            .Select(path => published.FirstOrDefault(page => page.UrlPath == path))
            .OfType<ContentSummary>()
            .Select(page => new MethodologyLink(page.Title, page.UrlPath))
            .ToList();

        return links.Count == 0 ? null : new MethodologyLinksModel(text["Heading"].Value, links);
    }
}
