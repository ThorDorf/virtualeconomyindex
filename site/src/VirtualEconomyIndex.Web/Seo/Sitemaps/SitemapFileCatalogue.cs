namespace VirtualEconomyIndex.Web.Seo.Sitemaps;

/// <summary>The sitemap files of every registered provider, with duplicate file names removed.</summary>
public sealed partial class SitemapFileCatalogue(IEnumerable<ISitemapSectionProvider> providers, ILogger<SitemapFileCatalogue> logger)
{
    private readonly IReadOnlyList<ISitemapSectionProvider> providers = providers
        .OrderBy(provider => provider.SectionName, StringComparer.Ordinal)
        .ToList();

    /// <summary>Every file once, ordered by file name (ordinal). A repeated file name is logged at Critical and omitted.</summary>
    public async Task<IReadOnlyList<SitemapSectionFile>> GetFilesAsync(CancellationToken cancellationToken)
    {
        var byName = new Dictionary<string, SitemapSectionFile>(StringComparer.Ordinal);
        foreach (var provider in providers)
        {
            var files = await provider.GetFilesAsync(cancellationToken);
            foreach (var file in files)
            {
                if (byName.TryGetValue(file.FileName, out var first))
                {
                    LogDuplicateFileName(logger, file.FileName, first.Provider.SectionName, provider.SectionName);
                    continue;
                }

                byName.Add(file.FileName, new SitemapSectionFile(provider, file));
            }
        }

        return byName.Values.OrderBy(entry => entry.File.FileName, StringComparer.Ordinal).ToList();
    }

    /// <summary>Whether the file holds at least one URL; a file with none is left out of the index.</summary>
    public static async Task<bool> HasUrlsAsync(SitemapSectionFile entry, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entry);

        await using var enumerator = entry.Provider
            .GetUrlsAsync(entry.File.FileName, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);
        return await enumerator.MoveNextAsync();
    }

    [LoggerMessage(
        Level = LogLevel.Critical,
        Message = "Sitemap file {FileName} is offered by sections {FirstSectionName} and {DuplicateSectionName}; the duplicate is omitted.")]
    private static partial void LogDuplicateFileName(ILogger logger, string fileName, string firstSectionName, string duplicateSectionName);
}
