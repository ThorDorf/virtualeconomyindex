using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Methodology.Pages;

/// <summary>
/// Adds <c>/methodology/</c> to the static sitemap, with the change time of its content file. The hub is left out while it has
/// no document, and also when its document cannot be read (the database or the file is unavailable): the sitemap then still
/// lists every other page instead of failing as a whole, and the failure is logged as a warning.
/// </summary>
public sealed partial class MethodologySitemapPathSource(
    IContentDocumentService contentDocumentService,
    ILogger<MethodologySitemapPathSource> logger) : StaticSitemapPathSource
{
    protected override async ValueTask<IReadOnlyList<SitemapUrl>> GetPathsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var document = await contentDocumentService.GetByUrlPathAsync(MethodologyPaths.Hub, cancellationToken);
            return document is null ? [] : [new SitemapUrl(MethodologyPaths.Hub, document.ModifiedAtUtc)];
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            LogHubUnreadable(exception, MethodologyPaths.Hub);
            return [];
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The methodology hub {Path} is left out of the sitemap because its document could not be read.")]
    private partial void LogHubUnreadable(Exception exception, string path);
}
