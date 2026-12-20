using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Glossary.Terms;

/// <summary>
/// Adds <c>/glossary/</c> to the static sitemap with the newest update date of its terms. The hub is left out while no term
/// is published, and when the list cannot be read, so the sitemap still lists every other page; the failure is logged.
/// </summary>
public sealed partial class GlossarySitemapPathSource(
    IContentDocumentService contentDocumentService,
    ILogger<GlossarySitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var terms = await GlossaryTermList.ReadAllAsync(contentDocumentService, cancellationToken);
            return terms.Count == 0
                ? []
                : [new SitemapUrl(GlossaryPaths.Hub, terms.Max(term => term.UpdatedOn).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc))];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogHubUnreadable(exception, GlossaryPaths.Hub);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The glossary hub {Path} is left out of the sitemap because its terms could not be read.")]
    private partial void LogHubUnreadable(Exception exception, string path);
}
