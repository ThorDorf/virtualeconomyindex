using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Features.Content.Documents;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary>Reads every published glossary term, page after page of <see cref="IContentDocumentService.ListAsync"/>.</summary>
public static class GlossaryTermList
{
    /// <summary>The upper bound of pages read, so a faulty list query can never loop forever.</summary>
    private const int MaximumPageCount = 100;

    public static async Task<IReadOnlyList<ContentSummary>> ReadAllAsync(IContentDocumentService contentDocumentService, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contentDocumentService);

        var terms = new List<ContentSummary>();
        for (var pageNumber = 1; pageNumber <= MaximumPageCount; pageNumber++)
        {
            var page = await contentDocumentService.ListAsync(ContentType.GlossaryTerm, pageNumber, cancellationToken);
            if (page.Count == 0)
            {
                break;
            }

            terms.AddRange(page);
        }

        return terms;
    }
}
