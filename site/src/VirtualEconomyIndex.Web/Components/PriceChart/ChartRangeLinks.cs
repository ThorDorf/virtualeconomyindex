using Microsoft.AspNetCore.WebUtilities;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Web.Components.ChartRendering;

namespace VirtualEconomyIndex.Web.Components.PriceChart;

/// <summary>
/// Builds the five range links of a chart (design document section 4.2, decision PROD-8). Pure: the default range
/// (90 days) is the bare URL, every other link adds <c>range=…</c>, parameters of the page that are not <c>range</c>
/// are kept in their order, every open link ends in <c>#chart</c>, and a locked range links to the pricing page.
/// </summary>
public static class ChartRangeLinks
{
    public const string RangeParameter = "range";
    public const string Fragment = "#chart";
    public const string PricingUrl = "/pricing/";

    /// <summary>The ranges in display order.</summary>
    public static IReadOnlyList<ChartRange> All { get; } =
        [ChartRange.SevenDays, ChartRange.ThirtyDays, ChartRange.NinetyDays, ChartRange.OneYear, ChartRange.All];

    /// <summary>The range shown when the URL has no <c>range</c> parameter.</summary>
    public static ChartRange Default => ChartRange.NinetyDays;

    /// <summary>The query-string value of <paramref name="range"/>.</summary>
    public static string Value(ChartRange range) => range switch
    {
        ChartRange.OneDay => MoversWindowKeys.Hours24,
        ChartRange.SevenDays => "7-days",
        ChartRange.ThirtyDays => "30-days",
        ChartRange.NinetyDays => "90-days",
        ChartRange.OneYear => "1-year",
        ChartRange.All => "all",
        _ => throw new ArgumentOutOfRangeException(nameof(range), range, "Unknown chart range."),
    };

    /// <summary>The links for the page at <paramref name="path"/> with <paramref name="query"/>.</summary>
    /// <exception cref="ArgumentException"><paramref name="current"/> is one of <paramref name="lockedRanges"/>.</exception>
    public static IReadOnlyList<ChartRangeLink> Build(
        string path,
        QueryString query,
        ChartRange current,
        IReadOnlyList<ChartRange> lockedRanges)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentNullException.ThrowIfNull(lockedRanges);
        if (lockedRanges.Contains(current))
        {
            throw new ArgumentException("The range being shown cannot be locked: locked data is never sent.", nameof(lockedRanges));
        }

        var kept = new List<KeyValuePair<string, string?>>();
        foreach (var pair in QueryHelpers.ParseQuery(query.Value))
        {
            if (string.Equals(pair.Key, RangeParameter, StringComparison.Ordinal))
            {
                continue;
            }

            foreach (var value in pair.Value)
            {
                kept.Add(new KeyValuePair<string, string?>(pair.Key, value));
            }
        }

        return All
            .Select(range =>
            {
                var isLocked = lockedRanges.Contains(range);
                return new ChartRangeLink(range, Value(range), isLocked ? PricingUrl : OpenUrl(path, kept, range), isLocked, range == current);
            })
            .ToList();
    }

    private static string OpenUrl(string path, List<KeyValuePair<string, string?>> kept, ChartRange range)
    {
        var parameters = new List<KeyValuePair<string, string?>>(kept);
        if (range != Default)
        {
            parameters.Add(new KeyValuePair<string, string?>(RangeParameter, Value(range)));
        }

        var url = parameters.Count == 0 ? path : QueryHelpers.AddQueryString(path, parameters);
        return url + Fragment;
    }
}
