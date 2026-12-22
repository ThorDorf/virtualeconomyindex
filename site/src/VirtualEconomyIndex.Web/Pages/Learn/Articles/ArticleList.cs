using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Pages.Learn.Articles;

/// <summary>Reads every published article and guide, newest first, page after page of <see cref="IContentDocumentService.ListAsync"/>.</summary>
public static class ArticleList
{
    /// <summary>The upper bound of pages read, so a faulty list query can never loop forever.</summary>
    private const int MaximumPageCount = 100;

    public static async Task<IReadOnlyList<ContentSummary>> ReadAllAsync(IContentDocumentService contentDocumentService, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contentDocumentService);

        var articles = new List<ContentSummary>();
        for (var pageNumber = 1; pageNumber <= MaximumPageCount; pageNumber++)
        {
            var page = await contentDocumentService.ListAsync(ContentType.Article, pageNumber, cancellationToken);
            if (page.Count == 0)
            {
                break;
            }

            articles.AddRange(page);
        }

        return articles;
    }
}
