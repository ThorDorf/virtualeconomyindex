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
    IOptions<NotificationsOptions> notificationsOptions)
{
    private const string HomePath = "/";
    private const int SourcesInNote = 3;

    public VisitorReportPayload Compose(VisitorReport report, VisitorPeriod period)
    {
        ArgumentNullException.ThrowIfNull(report);

        var sources = report.Landings
            .GroupBy(landing => landing.Source, StringComparer.Ordinal)
            .Select(source => (Name: source.Key, Count: source.Sum(landing => landing.Count), Pages: source.OrderByDescending(landing => landing.Count).ToList()))
            .OrderByDescending(source => source.Count).ThenBy(source => source.Name, StringComparer.Ordinal)
            .ToList();
        var landings = report.Landings
            .GroupBy(landing => landing.Path, StringComparer.Ordinal)
            .Select(page => (Path: page.Key, Count: page.Sum(landing => landing.Count), Sources: page.OrderByDescending(landing => landing.Count).Take(SourcesInNote)))
            .OrderByDescending(page => page.Count).ThenBy(page => page.Path, StringComparer.Ordinal)
            .ToList();
        var number = Number(report.Visits);
        var heading = text[$"Heading.{period}.{(report.Visits == 1 ? "One" : "Many")}"].Value;
        var rows = options.Value.Rows;

        var sections = new List<VisitorReportSection>();
        Add("Sources", sources.Take(rows).Select(source => new VisitorReportRow(source.Name, Number(source.Count), NoteOf(source.Pages))));
        Add("Landings", landings.Take(rows).Select(page => new VisitorReportRow(
            PageName(page.Path),
            Number(page.Count),
            string.Join(", ", page.Sources.Select(landing => landing.Source)),
            UrlOf(page.Path))));
        Add("Next", report.NextPages.Take(rows).Select(page => new VisitorReportRow(PageName(page.Path), Number(page.Count), null, UrlOf(page.Path))));
        if (report.Visits > 0)
        {
            Add("Actions",
            [
                new VisitorReportRow(text["PagesPerVisit"].Value, ((double)report.Pages / report.Visits).ToString("0.0", CultureInfo.InvariantCulture)),
                new VisitorReportRow(text["GamesStarted"].Value, Number(report.GamesStarted), report.QuestionsAnswered == 0 ? null : text["QuestionsAnswered", Number(report.QuestionsAnswered)].Value),
                new VisitorReportRow(text["MarketplaceClicks"].Value, Number(report.MarketplaceClicks)),
                new VisitorReportRow(text["NewAccounts"].Value, Number(report.NewAccounts)),
            ]);
        }

        return new VisitorReportPayload(
            sources.Count == 0 ? $"{number} {heading}" : text["SubjectWithSource", number, heading, sources[0].Name, Number(sources[0].Count)].Value,
            number,
            heading,
            text["Lead." + period, Number(report.VisitsBefore), Number(report.ProgramVisits), Number(report.OwnVisits)].Value,
            sections,
            text["Footer"].Value,
            UrlOf(VirtualEconomyIndex.Web.Pages.Owner.Visitors.IndexModel.PagePath));

        void Add(string name, IEnumerable<VisitorReportRow> rowsOfSection)
        {
            var list = rowsOfSection.ToList();
            if (list.Count > 0)
            {
                sections.Add(new VisitorReportSection(text["Section." + name].Value, list));
            }
        }
    }

    /// <summary>The page most of them came to, or null when no page stands out.</summary>
    private string? NoteOf(List<VisitorLanding> pages) => pages.Count == 1
        ? text["AllTo", PageName(pages[0].Path)].Value
        : pages[0].Count > pages[1].Count ? text["MostTo", PageName(pages[0].Path)].Value : null;

    private static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);

    private string PageName(string path) => path == HomePath ? text["FrontPage"].Value : path;

    private string UrlOf(string path) => notificationsOptions.Value.SiteBaseUrl.TrimEnd('/') + path;
}
