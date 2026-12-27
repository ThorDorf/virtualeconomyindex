using System.Globalization;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.AccountServices.NotificationOutbox;
using VirtualEconomyIndex.Notifications.Delivery;
using VirtualEconomyIndex.Web.Features.Analytics.MorningEmail;

namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>Puts a visitor report into words, the same for the morning email and for <c>/owner/visitors/</c>.</summary>
public sealed class VisitorReportComposer(
    IStringLocalizer<VisitorReportComposer> text,
    IOptions<MorningEmailOptions> options,
    IOptions<VisitorOptions> visitorOptions,
    IOptions<NotificationsOptions> notificationsOptions)
{
    /// <summary>The whole report as the morning email shows it.</summary>
    public VisitorReportPayload Compose(VisitorReport report, VisitorPeriod period)
    {
        ArgumentNullException.ThrowIfNull(report);

        var sources = Sources(report);
        var number = Number(report.Visits);
        var heading = Heading(report, period);
        var sections = new List<VisitorReportSection>();
        Add("Sources", sources.Select(source => new VisitorReportRow(source.Name, source.Value, source.Note)));
        Add("Opened", Opened(report).Select(page => new VisitorReportRow(page.Name, page.Value, page.Note, UrlOf(page.Path!))));
        Add("Clicks", Clicks(report).Select(shop => new VisitorReportRow(shop.Name, shop.Value, shop.Note)));
        Add("Actions", Actions(report).Select(action => new VisitorReportRow(action.Name, action.Value, action.Note)));

        return new VisitorReportPayload(
            sources.Count == 0 ? $"{number} {heading}" : text["SubjectWithSource", number, heading, sources[0].Name, sources[0].Value].Value,
            number,
            heading,
            PageListNote(report) is { } note ? $"{Trend(report, period).TrimEnd('.')}. {note}" : Trend(report, period),
            sections,
            LeftOut(report) + " " + text["Footer"].Value,
            UrlOf(VirtualEconomyIndex.Web.Pages.Owner.Visitors.IndexModel.PagePath));

        void Add(string name, IEnumerable<VisitorReportRow> rows)
        {
            var list = rows.ToList();
            if (list.Count > 0)
            {
                sections.Add(new VisitorReportSection(text["Section." + name].Value, list));
            }
        }
    }

    public string Heading(VisitorReport report, VisitorPeriod period)
    {
        ArgumentNullException.ThrowIfNull(report);
        return text[$"Heading.{period}.{(report.Visits == 1 ? "One" : "Many")}"].Value;
    }

    /// <summary>Whether it is going up: against as many days before, or why that cannot be said yet.</summary>
    public string Trend(VisitorReport report, VisitorPeriod period)
    {
        ArgumentNullException.ThrowIfNull(report);

        if (report.VisitsBefore is not { } before)
        {
            return text["NotComparable", visitorOptions.Value.ComparableFrom.ToString("d MMMM", CultureInfo.InvariantCulture)].Value;
        }

        if (period == VisitorPeriod.Today || before == 0)
        {
            return text["Before." + period, Number(before)].Value;
        }

        var percent = Math.Round(100.0 * (report.Visits - before) / before);
        var direction = percent > 0 ? "Up" : percent < 0 ? "Down" : "Same";
        return text[$"Trend.{direction}", Math.Abs(percent).ToString("N0", CultureInfo.InvariantCulture), text["Before." + period, Number(before)].Value].Value;
    }

    /// <summary>The visits that look like a program reading page after page, which are not in the number; null when there are none.</summary>
    public string? PageListNote(VisitorReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return report.PageListVisits == 0 ? null : text["PageList", Number(report.PageListVisits)].Value;
    }

    public IReadOnlyList<VisitorReportLine> Sources(VisitorReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return
        [
            .. report.Landings
                .GroupBy(landing => landing.Source, StringComparer.Ordinal)
                .Select(source => new VisitorReportLine(source.Key, source.Sum(landing => landing.Count), NoteOf(report, [.. source.OrderByDescending(landing => landing.Count)])))
                .OrderByDescending(source => source.Count).ThenBy(source => source.Name, StringComparer.Ordinal)
                .Take(options.Value.Rows),
        ];
    }

    public IReadOnlyList<VisitorReportLine> Opened(VisitorReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return
        [
            .. report.OpenedPages.Take(options.Value.Rows).Select(page =>
            {
                var name = report.PageNames[page.Path];
                return new VisitorReportLine(name.Name, page.Count, name.Note, page.Path, name.ImageKey);
            }),
        ];
    }

    public IReadOnlyList<VisitorReportLine> Clicks(VisitorReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return
        [
            .. report.MarketplaceClicks.Take(options.Value.Rows).Select(shop => new VisitorReportLine(
                shop.MarketplaceName,
                shop.Clicks,
                shop.EarningClicks == 0 ? text["CannotEarn"].Value : shop.EarningClicks == shop.Clicks ? text["CanEarn"].Value : text["SomeCanEarn", Number(shop.EarningClicks)].Value)),
        ];
    }

    public IReadOnlyList<VisitorReportLine> Actions(VisitorReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        if (report.Visits == 0)
        {
            return [];
        }

        // A program that reads page after page also opens pages from one another, and nobody can tell those from the pages of people.
        List<VisitorReportLine> pagesPerVisit = report.PageListVisits > 0
            ? []
            : [new VisitorReportLine(text["PagesPerVisit"].Value, report.Pages) { Value = ((double)report.Pages / report.Visits).ToString("0.0", CultureInfo.InvariantCulture) }];
        return
        [
            .. pagesPerVisit,
            new VisitorReportLine(text["GamesStarted"].Value, report.GamesStarted, report.QuestionsAnswered == 0 ? null : text["QuestionsAnswered", Number(report.QuestionsAnswered)].Value),
            new VisitorReportLine(text["NewAccounts"].Value, report.NewAccounts),
        ];
    }

    /// <summary>What is in no number: programs and ourselves.</summary>
    public string LeftOut(VisitorReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return text["LeftOut", Number(report.ProgramVisits), Number(report.OwnVisits)].Value;
    }

    private static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>The page most of them came to, or null when no page stands out.</summary>
    private string? NoteOf(VisitorReport report, List<VisitorLanding> pages) => pages.Count == 1
        ? text["AllTo", report.PageNames[pages[0].Path].Name].Value
        : pages[0].Count > pages[1].Count ? text["MostTo", report.PageNames[pages[0].Path].Name].Value : null;

    private string UrlOf(string path) => notificationsOptions.Value.SiteBaseUrl.TrimEnd('/') + path;
}
