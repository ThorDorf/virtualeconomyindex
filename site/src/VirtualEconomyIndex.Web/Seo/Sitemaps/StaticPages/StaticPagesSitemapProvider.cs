using System.Runtime.CompilerServices;
using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Site;

namespace VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;

/// <summary>
/// The <c>static</c> sitemap section (playbook section 4.6): every hand-made page that has no row in
/// <c>page_index_states</c>, sorted by path and split into files <c>pages-1.xml</c>, <c>pages-2.xml</c>, … of at most
/// <see cref="SitemapOptions.MaximumUrlsPerFile"/> URLs. The files are not named <c>static-*</c>, because the sitemap
/// assignment job stores that name for content pages and the catalogue serves each file name only once.
/// </summary>
public sealed class StaticPagesSitemapProvider(
    IEnumerable<IStaticSitemapPathSource> sources,
    IPageIndexStateQuery pageIndexStateQuery,
    IOptions<SitemapOptions> options) : ISitemapSectionProvider
{
    private const string Section = "static";
    private const string FileNamePrefix = "pages-";
    private const string FileNameSuffix = ".xml";

    private readonly int maximumUrlsPerFile = options.Value.MaximumUrlsPerFile;

    public string SectionName => Section;

    public async Task<IReadOnlyList<SitemapFile>> GetFilesAsync(CancellationToken cancellationToken)
    {
        var slices = await BuildSlicesAsync(cancellationToken);
        return slices
            .Select((slice, index) => new SitemapFile(FileNameFor(index + 1), slice.Max(url => url.LastModifiedUtc)))
            .ToList();
    }

    public async IAsyncEnumerable<SitemapUrl> GetUrlsAsync(string fileName, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        var slices = await BuildSlicesAsync(cancellationToken);
        var number = ParseFileNumber(fileName);
        if (number is null || number.Value > slices.Count)
        {
            yield break;
        }

        foreach (var url in slices[number.Value - 1])
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return url;
        }
    }

    private async Task<List<List<SitemapUrl>>> BuildSlicesAsync(CancellationToken cancellationToken)
    {
        var byPath = new Dictionary<string, SitemapUrl>(StringComparer.Ordinal);
        foreach (var source in sources)
        {
            await foreach (var url in source.GetUrlsAsync(cancellationToken).WithCancellation(cancellationToken))
            {
                // A path offered twice keeps its newest change time, so the result does not depend on source order.
                if (!byPath.TryGetValue(url.Path, out var existing) || url.LastModifiedUtc > existing.LastModifiedUtc)
                {
                    byPath[url.Path] = url;
                }
            }
        }

        var remaining = new List<SitemapUrl>();
        foreach (var url in byPath.Values)
        {
            // Pages with an index-state row belong to the programmatic sections (SEO-013).
            if (await pageIndexStateQuery.GetAsync(url.Path, cancellationToken) is null)
            {
                remaining.Add(url);
            }
        }

        var sorted = remaining.OrderBy(url => url.Path, StringComparer.Ordinal).ToList();
        var slices = new List<List<SitemapUrl>>();
        for (var start = 0; start < sorted.Count; start += maximumUrlsPerFile)
        {
            slices.Add(sorted.GetRange(start, Math.Min(maximumUrlsPerFile, sorted.Count - start)));
        }

        return slices;
    }

    private static string FileNameFor(int number) =>
        FileNamePrefix + number.ToString(CultureInfo.InvariantCulture) + FileNameSuffix;

    private static int? ParseFileNumber(string fileName)
    {
        if (!fileName.StartsWith(FileNamePrefix, StringComparison.Ordinal) || !fileName.EndsWith(FileNameSuffix, StringComparison.Ordinal))
        {
            return null;
        }

        var digits = fileName[FileNamePrefix.Length..^FileNameSuffix.Length];
        if (digits.Length == 0 || !digits.All(char.IsAsciiDigit))
        {
            return null;
        }

        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number >= 1 ? number : null;
    }
}
