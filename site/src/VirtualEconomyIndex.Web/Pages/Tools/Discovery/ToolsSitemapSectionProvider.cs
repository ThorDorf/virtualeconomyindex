using System.Runtime.CompilerServices;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo.Sitemaps;

namespace VirtualEconomyIndex.Web.Pages.Tools.Discovery;

/// <summary>
/// The <c>tools</c> sitemap section (decision SEO-5). Tools are cohort 0 (decision SEO-2), so every registered tool is
/// listed, together with the tools hub of each game that has at least one tool. The file is named <c>tools.xml</c>
/// because the sitemap endpoint serves only names ending in <c>.xml</c>.
/// </summary>
public sealed class ToolsSitemapSectionProvider(IEnumerable<IToolDescriptor> descriptors) : ISitemapSectionProvider
{
    private const string Section = "tools";
    private const string FileName = Section + ".xml";

    private readonly List<IToolDescriptor> allDescriptors = descriptors.ToList();

    public string SectionName => Section;

    public Task<IReadOnlyList<SitemapFile>> GetFilesAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<SitemapFile> files = allDescriptors.Count == 0
            ? []
            : [new SitemapFile(FileName, ToUtc(allDescriptors.Max(descriptor => descriptor.LastModifiedOn)))];
        return Task.FromResult(files);
    }

    public async IAsyncEnumerable<SitemapUrl> GetUrlsAsync(string fileName, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fileName);

        await Task.CompletedTask;
        if (!string.Equals(fileName, FileName, StringComparison.Ordinal))
        {
            yield break;
        }

        foreach (var url in BuildUrls())
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return url;
        }
    }

    /// <summary>Each game's hub, dated by the newest change of its tools, followed by its tools in catalogue order.</summary>
    private List<SitemapUrl> BuildUrls()
    {
        var urls = new List<SitemapUrl>();
        var gameGroups = allDescriptors
            .GroupBy(descriptor => descriptor.GameSlug, StringComparer.Ordinal)
            .OrderBy(group => group.Key, StringComparer.Ordinal);
        foreach (var gameGroup in gameGroups)
        {
            urls.Add(new SitemapUrl(ToolsDiscoveryPaths.HubPath(gameGroup.Key), ToUtc(gameGroup.Max(descriptor => descriptor.LastModifiedOn))));
            foreach (var descriptor in gameGroup.OrderBy(tool => tool.Order).ThenBy(tool => tool.ToolSlug, StringComparer.Ordinal))
            {
                urls.Add(new SitemapUrl(ToolsDiscoveryPaths.ToolPagePath(descriptor), ToUtc(descriptor.LastModifiedOn)));
            }
        }

        return urls;
    }

    private static DateTime ToUtc(DateOnly date) => date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
}
