using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.GlossaryTermLayout;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.EditorialSupport.Showcase;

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

    /// <summary>A link with the picture of the term for each of <paramref name="terms"/>, in the order given.</summary>
    public static async Task<IReadOnlyList<GlossaryLink>> BuildLinksAsync(
        IContentDocumentService contentDocumentService,
        IEditorialShowcaseBuilder showcaseBuilder,
        IEnumerable<ContentSummary> terms,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(contentDocumentService);
        ArgumentNullException.ThrowIfNull(showcaseBuilder);
        ArgumentNullException.ThrowIfNull(terms);

        var links = new List<GlossaryLink>();
        foreach (var term in terms)
        {
            var document = await contentDocumentService.GetByUrlPathAsync(term.UrlPath, cancellationToken);
            var picture = document is null ? null : await showcaseBuilder.BuildPictureAsync(document, cancellationToken);
            var name = document?.FrontMatter.Term is { Length: > 0 } text ? text : term.Title;
            links.Add(new GlossaryLink(name, term.UrlPath, picture?.ImageKey, picture?.Tint));
        }

        return links;
    }
}
