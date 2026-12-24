using System.Runtime.CompilerServices;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Tools.Discovery;

/// <summary>
/// The <c>tools</c> sitemap section (decision SEO-5). Tools are cohort 0 (decision SEO-2), so every tool of
/// a released game is listed, together with the tools hub of each such game that has several. The file is named <c>tools.xml</c>
/// because the sitemap endpoint serves only names ending in <c>.xml</c>.
/// </summary>
public sealed class ToolsSitemapSectionProvider(IEnumerable<IToolDescriptor> descriptors, IGameListQuery gameListQuery) : ISitemapSectionProvider
{
    private const string Section = "tools";
    private const string FileName = Section + ".xml";

    private readonly List<IToolDescriptor> allDescriptors = descriptors.ToList();

    public string SectionName => Section;

    public async Task<IReadOnlyList<SitemapFile>> GetFilesAsync(CancellationToken cancellationToken)
    {
        var released = await ToolsDiscoveryPaths.ReleasedAsync(allDescriptors, gameListQuery, cancellationToken);
        return released.Count == 0 ? [] : [new SitemapFile(FileName, ToUtc(released.Max(descriptor => descriptor.LastModifiedOn)))];
    }

    public async IAsyncEnumerable<SitemapUrl> GetUrlsAsync(string fileName, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        if (!string.Equals(fileName, FileName, StringComparison.Ordinal))
        {
            yield break;
        }

        foreach (var url in BuildUrls(await ToolsDiscoveryPaths.ReleasedAsync(allDescriptors, gameListQuery, cancellationToken)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return url;
        }
    }

    /// <summary>The page of every game's tools, then each game's hub, dated by the newest change of its tools, followed by its tools in catalogue order.</summary>
    private static List<SitemapUrl> BuildUrls(IReadOnlyList<IToolDescriptor> released)
    {
        var urls = new List<SitemapUrl>();
        if (released.Count > 0)
        {
            urls.Add(new SitemapUrl(ToolsDiscoveryPaths.OverviewPath, ToUtc(released.Max(descriptor => descriptor.LastModifiedOn))));
        }

        var gameGroups = released
            .GroupBy(descriptor => descriptor.GameSlug, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal);
        foreach (var gameGroup in gameGroups)
        {
            // The hub of a game with one tool only leads to that tool.
            if (gameGroup.Count() > 1)
            {
                urls.Add(new SitemapUrl(ToolsDiscoveryPaths.HubPath(gameGroup.Key), ToUtc(gameGroup.Max(descriptor => descriptor.LastModifiedOn))));
            }

            foreach (var descriptor in gameGroup.OrderBy(tool => tool.Order).ThenBy(tool => tool.ToolSlug, StringComparer.Ordinal))
            {
                urls.Add(new SitemapUrl(ToolsDiscoveryPaths.ToolPagePath(descriptor), ToUtc(descriptor.LastModifiedOn)));
            }
        }

        return urls;
    }

    private static DateTime ToUtc(DateOnly date) => date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}
