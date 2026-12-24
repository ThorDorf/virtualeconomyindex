using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Navigation;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>The footer link "Statistics", printed only while its page is served.</summary>
public sealed class StatisticsNavigationEntryProvider(INavigationTargetAvailability availability, IOptions<StatisticsPageOptions> options) : INavigationEntryProvider
{
    /// <summary>After "Indexes" in the same column.</summary>
    public const int FooterOrder = 45;

    private const string ColumnPath = "/indexes/";

    public async ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
    {
        var path = StatisticsPaths.Topic(options.Value.FooterTopicSlug);
        return await availability.IsContentAvailableAsync(path, cancellationToken)
            ? [new NavigationEntry(NavigationArea.Footer, "FooterStatistics", typeof(StatisticsNavigationEntryProvider), path, FooterOrder, ColumnPath)]
            : [];
    }
}
