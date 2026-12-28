namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// Finds the visits of a program that reads page after page and otherwise behaves like a browser. One visit does not give it away,
/// the day does: many different addresses opened a few times each, always without a page before. People without a source, such as the
/// viewers of a video, come to the front page or many of them to the same page, and those visits stay in the number.
/// </summary>
public static class PageListReading
{
    private const string FrontPagePath = "/";

    /// <summary>The visits of one day that look like a program; empty on a day without that pattern.</summary>
    public static IReadOnlyList<VisitorLanding> Find(DateOnly day, IReadOnlyCollection<VisitorLanding> landingsOfDay, VisitorOptions options)
    {
        ArgumentNullException.ThrowIfNull(landingsOfDay);
        ArgumentNullException.ThrowIfNull(options);

        List<VisitorLanding> scattered =
        [
            .. landingsOfDay.Where(landing => landing.Source == options.NoAddressSource
                && landing.Path != FrontPagePath
                && landing.Count <= options.PageListReading.MaximumVisitsPerPage),
        ];

        // On a day when people from known sources also come to many pages a few at a time, as from a search engine, those without a source
        // may be people as well. Many people on one page, as from a link on Reddit, say nothing about that.
        var scatteredWithSource = landingsOfDay
            .Where(landing => landing.Source != options.NoAddressSource && landing.Count <= options.PageListReading.MaximumVisitsPerPage)
            .Sum(landing => landing.Count);
        if (scattered.Count < options.PageListReading.MinimumPages || scattered.Sum(landing => landing.Count) <= scatteredWithSource)
        {
            return [];
        }

        // The program was there that day, and its visits to the calculators cannot be told from those of people.
        return day >= options.PageListReading.ChoicesCountedFrom
            ? scattered
            : [.. scattered.Union(landingsOfDay.Where(landing => landing.Source == options.NoAddressSource && VisitPageTypeMapper.Map(landing.Path) == VisitPageType.Tool))];
    }
}
