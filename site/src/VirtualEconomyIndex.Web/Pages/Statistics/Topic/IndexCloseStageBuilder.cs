using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Web.Components.Breadcrumb;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;

namespace VirtualEconomyIndex.Web.Pages.Statistics.Topic;

/// <summary>
/// A stage with the daily closes of an index, for pages people quote from: the number is the last close, which never changes
/// afterwards, and the note names its date.
/// </summary>
public sealed class IndexCloseStageBuilder(IndexPageBodyBuilder indexText, IDisplayFormatter formatter, IStringLocalizer<StatisticsTopicModel> text)
{
    /// <summary>The stage, or null while the index has no line to draw.</summary>
    public StageContent? Build(IndexListEntryReadModel? index, string name, IReadOnlyList<BreadcrumbItem> trail)
    {
        if (index is null || index.Sparkline.Count < 2)
        {
            return null;
        }

        var last = index.Sparkline[^1];
        return indexText.BuildStage(
            index.Slug,
            name,
            trail,
            [.. index.Sparkline.Select(point => new ChartPoint(point.Date, point.Value))],
            indexText.FormatValue(index.Slug, last.Value),
            changePercent: null,
            text["CloseNote", index.Name, formatter.FormatDate(new DateTimeOffset(last.Date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero))].Value,
            updatedAtUtc: null) with
        {
            Identifier = null,
        };
    }
}
