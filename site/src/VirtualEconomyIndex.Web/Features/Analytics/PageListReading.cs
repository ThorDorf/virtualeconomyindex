namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Finds the visits of a program that reads page after page and otherwise behaves like a browser. One visit does not give it away,
/// the day does: many different pages opened a few times each, always without a page before. People without a source, such as the
/// viewers of a video, come to the front page or many of them to the same page, and those visits stay in the number.
/// </summary>
public static class PageListReading
{
    private const string FrontPagePath = "/";

    /// <summary>The visits of one day that look like a program; empty on a day without that pattern.</summary>
    public static IReadOnlyList<VisitorLanding> Find(IReadOnlyCollection<VisitorLanding> landingsOfDay, VisitorOptions options)
    {
        ArgumentNullException.ThrowIfNull(landingsOfDay);
        ArgumentNullException.ThrowIfNull(options);

        List<VisitorLanding> scattered =
        [
            .. landingsOfDay.Where(landing => landing.Source == options.NoAddressSource
                && landing.Path != FrontPagePath
                && landing.Count <= options.PageListReading.MaximumVisitsPerPage),
        ];
        var visitsWithSource = landingsOfDay.Where(landing => landing.Source != options.NoAddressSource).Sum(landing => landing.Count);
        return scattered.Count >= options.PageListReading.MinimumPages && scattered.Sum(landing => landing.Count) > visitsWithSource ? scattered : [];
    }
}
