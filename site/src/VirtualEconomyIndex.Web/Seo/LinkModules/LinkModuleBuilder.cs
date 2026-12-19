using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Web.Seo.LinkModules;

public sealed partial class LinkModuleBuilder(
    IOptions<LinkModuleOptions> options,
    AnchorTextRules anchorTextRules,
    ILogger<LinkModuleBuilder> logger) : ILinkModuleBuilder
{
    public LinkModule? Build(string pageType, string moduleName, string currentPath, IEnumerable<LinkCandidate> candidates)
    {
        ArgumentException.ThrowIfNullOrEmpty(pageType);
        ArgumentException.ThrowIfNullOrEmpty(moduleName);
        ArgumentNullException.ThrowIfNull(currentPath);
        ArgumentNullException.ThrowIfNull(candidates);

        LinkModuleOptions settings = options.Value;
        bool isCounted = settings.Maximums.TryGetValue($"{pageType}:{moduleName}", out int maximum);
        HashSet<string> seenPaths = new(StringComparer.Ordinal);
        List<LinkModuleEntry> entries = [];

        foreach (LinkCandidate candidate in candidates)
        {
            if (candidate.TargetState == IndexState.Hidden
                || string.Equals(candidate.Path, currentPath, StringComparison.Ordinal)
                || candidate.Path.Contains('?', StringComparison.Ordinal)
                || seenPaths.Contains(candidate.Path))
            {
                continue;
            }

            if (!anchorTextRules.IsAcceptable(candidate.Text))
            {
                LogRefusedAnchor(pageType, moduleName, candidate.Path, candidate.Text);
                continue;
            }

            seenPaths.Add(candidate.Path);
            entries.Add(new LinkModuleEntry(candidate.Text, candidate.Path));
            if (isCounted && entries.Count == maximum)
            {
                break;
            }
        }

        return entries.Count < settings.MinimumCandidates ? null : new LinkModule(moduleName, entries);
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Link module {PageType}:{ModuleName} refused the anchor text '{AnchorText}' for path {Path}.")]
    private partial void LogRefusedAnchor(string pageType, string moduleName, string path, string anchorText);
}
