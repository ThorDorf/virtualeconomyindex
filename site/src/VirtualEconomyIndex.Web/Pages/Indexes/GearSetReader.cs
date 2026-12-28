using System.Globalization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Components.SparklineRendering;
using VirtualEconomyIndex.Web.Pages.Indexes.Index;
using VirtualEconomyIndex.Web.Seo.IndexStates;

namespace VirtualEconomyIndex.Web.Pages.Indexes;

/// <summary>Reads the indexes as sets of items, for the front page, the pages of the games and the list of all sets.</summary>
public sealed class GearSetReader(IIndexListQuery indexListQuery, IndexTexts indexTexts, IPageIndexStateResolver indexStates, IOptions<IndexPageOptions> options)
{
    /// <summary>Every set with a value and a page: the leading ones first, in the order of the configuration.</summary>
    public async Task<IReadOnlyList<GearSet>> ReadAsync(CancellationToken cancellationToken)
    {
        var all = (await indexListQuery.GetAsync(cancellationToken)).Indexes;
        var sets = new List<GearSet>();
        foreach (var index in all.Where(index => index.CurrentValue is not null))
        {
            if (await indexStates.ResolveAsync(IndexPageBodyBuilder.IndexPath(index.Slug), cancellationToken) != IndexState.Hidden)
            {
                sets.Add(Of(index, all));
            }
        }

        return [.. sets.OrderBy(set => options.Value.LeadingSlugs.IndexOf(set.Slug) is >= 0 and var position ? position : int.MaxValue)];
    }

    /// <summary>The set that stands for its game.</summary>
    public bool IsLeading(GearSet set)
    {
        ArgumentNullException.ThrowIfNull(set);
        return options.Value.LeadingSlugs.Contains(set.Slug, StringComparer.Ordinal);
    }

    private GearSet Of(IndexListEntryReadModel index, IReadOnlyList<IndexListEntryReadModel> all)
    {
        var first = index.Constituents.Count == 0 ? null : index.Constituents[0];
        var level = indexTexts.LevelOf(index.Slug, index.Divisor, index.ConstituentCount, first?.SourceKey, first?.Units ?? 0m, index.CurrencyCode);
        var days = GapFiller.Fill(IndexPageBodyBuilder.EndAtCurrentValue(
            [.. index.Sparkline.Select(point => new ChartPoint(point.Date, point.Value))], index.CurrentValue, index.CurrentValueAtUtc));
        var line = SparklineRenderer.Render([.. days.Select(point => point.Value)], GearSet.LineWidth, GearSet.LineHeight);
        IReadOnlyList<string> pictures = index.Constituents.Count > 0
            ? [.. index.Constituents.Select(constituent => constituent.ImageSourceUrl).Distinct()]
            : indexTexts.BorrowedPicturesOf(index.Slug, all);
        return new GearSet(
            index.Slug,
            IndexPageBodyBuilder.IndexPath(index.Slug),
            index.GameSlug ?? string.Empty,
            index.GameName ?? string.Empty,
            indexTexts.Title(index.Slug, index.Name),
            pictures,
            indexTexts.LevelText(level, index.CurrentValue!.Value),
            index.Change7DaysPercent,
            line.IsEmpty ? null : line.PolylinePoints,
            level.AmountPerPoint is not null)
        {
            Moves = [.. GearSet.Spans.Select(span => Move(days, span)).OfType<GearSetSpan>()],
        };
    }

    private static GearSetSpan? Move(IReadOnlyList<ChartPoint> days, int span)
    {
        const double Edge = 3;
        const double SpanIsShortBelow = 0.8;
        var part = days.TakeLast(span + 1).Select(point => (double)point.Value).ToList();
        if (part.Count < 3 || part[0] <= 0)
        {
            return null;
        }

        double low = part.Min(), high = part.Max();
        string Height(double value) => (high > low ? Edge + (high - value) / (high - low) * (GearSet.LineHeight - 2 * Edge) : GearSet.LineHeight / 2.0).ToString("0.#", CultureInfo.InvariantCulture);
        var line = string.Join(' ', part.Select((value, index) => ((double)index / (part.Count - 1) * GearSet.LineWidth).ToString("0.#", CultureInfo.InvariantCulture) + "," + Height(value)));
        return new GearSetSpan(part.Count - 1, part.Count - 1 < span * SpanIsShortBelow, (decimal)((part[^1] / part[0] - 1) * 100), line, Height(part[0]));
    }
}
