using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Site;

namespace VirtualEconomyIndex.Web.Seo.Sitemaps.ProgrammaticPages;

/// <summary>
/// The <c>programmatic</c> sitemap section (playbook sections 4.6 and 4.7): every page that the worker assigned to a
/// sitemap file, such as the gated cohort files <c>cs2-items-cohort-01-1.xml</c> and the ungated editorial files
/// <c>learn-1.xml</c>. The stored assignment is read through the sitemap queries, which return only <c>Indexable</c> pages.
/// </summary>
public sealed partial class ProgrammaticPagesSitemapProvider(
    ISitemapFilesQuery sitemapFilesQuery,
    ISitemapUrlsQuery sitemapUrlsQuery,
    IOptions<SitemapOptions> options,
    ILogger<ProgrammaticPagesSitemapProvider> logger) : ISitemapSectionProvider
{
    private const string Section = "programmatic";
    private const string XmlExtension = ".xml";

    private readonly HashSet<string> filesWithSkippedPaths = new(StringComparer.Ordinal);

    public string SectionName => Section;

    public async Task<IReadOnlyList<SitemapFile>> GetFilesAsync(CancellationToken cancellationToken)
    {
        return (await ReadServedFilesAsync(cancellationToken))
            .Select(file => new SitemapFile(FileNameWithExtension(file.FileName), file.LastModifiedUtc))
            .ToList();
    }

    public async IAsyncEnumerable<SitemapUrl> GetUrlsAsync(string fileName, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var storedFileName = await FindStoredFileNameAsync(fileName, cancellationToken);
        if (storedFileName is null)
        {
            yield break;
        }

        var result = await sitemapUrlsQuery.GetAsync(storedFileName, cancellationToken);
        if (result is null)
        {
            yield break;
        }

        foreach (var url in result.Urls)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsSitemapPath(url.Path))
            {
                if (filesWithSkippedPaths.Add(fileName))
                {
                    LogSkippedPath(logger, url.Path, fileName);
                }

                continue;
            }

            yield return new SitemapUrl(url.Path, url.LastModifiedUtc);
        }
    }

    /// <summary>
    /// The file name as stored in <c>page_index_states</c>. The served name always ends in <c>.xml</c>; a stored name
    /// without an extension is served with <c>.xml</c> appended, so a request for either form reaches the same rows.
    /// </summary>
    private static string FileNameWithExtension(string storedFileName) =>
        Path.HasExtension(storedFileName) ? storedFileName : storedFileName + XmlExtension;

    private async Task<IEnumerable<SitemapFileReadModel>> ReadServedFilesAsync(CancellationToken cancellationToken)
    {
        var files = await sitemapFilesQuery.GetAsync(cancellationToken);
        return files.Files.Where(file =>
            !options.Value.OmittedFilePrefixes.Any(prefix => file.FileName.StartsWith(prefix, StringComparison.Ordinal)));
    }

    private async Task<string?> FindStoredFileNameAsync(string fileName, CancellationToken cancellationToken)
    {
        foreach (var file in await ReadServedFilesAsync(cancellationToken))
        {
            if (string.Equals(FileNameWithExtension(file.FileName), fileName, StringComparison.Ordinal))
            {
                return file.FileName;
            }
        }

        return null;
    }

    /// <summary>A sitemap path has no query string and ends with a slash (architecture section 5).</summary>
    private static bool IsSitemapPath(string path) =>
        !path.Contains('?', StringComparison.Ordinal) && path.EndsWith('/');

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Programmatic sitemap path {Path} in file {FileName} is not a clean path (query string or no trailing slash); it is left out.")]
    private static partial void LogSkippedPath(ILogger logger, string path, string fileName);
}
