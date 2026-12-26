namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>The visitors of some days, without anything about one person.</summary>
/// <param name="Visits">The estimated number of visits.</param>
/// <param name="VisitsBefore">The same for as many days before, or null when those days were counted in another way.</param>
/// <param name="Pages">Pages opened in those visits.</param>
/// <param name="ProgramVisits">Visits left out because a program made them.</param>
/// <param name="ProgramReasons">Those visits by what gave the program away.</param>
/// <param name="OwnVisits">Visits left out because we made them.</param>
/// <param name="PageListVisits">Visits left out because together they look like a program reading page after page (<see cref="PageListReading"/>).</param>
/// <param name="PageListPages">The different pages those visits opened.</param>
/// <param name="Landings">The visits by source and first page.</param>
/// <param name="NextPages">The pages opened from another page of the site.</param>
/// <param name="GamesStarted">Price games in which a first answer was given.</param>
/// <param name="QuestionsAnswered">Questions of price games that were answered.</param>
/// <param name="MarketplaceClicks">Clicks to each marketplace, most first.</param>
/// <param name="PageNames">The names of the pages in <paramref name="Landings"/> and <paramref name="NextPages"/>.</param>
/// <param name="NewAccounts">Accounts made.</param>
public sealed record VisitorReport(
    long Visits,
    long? VisitsBefore,
    long Pages,
    long ProgramVisits,
    IReadOnlyDictionary<ProgramReason, long> ProgramReasons,
    long OwnVisits,
    long PageListVisits,
    int PageListPages,
    IReadOnlyList<VisitorLanding> Landings,
    IReadOnlyList<VisitedPage> NextPages,
    long GamesStarted,
    long QuestionsAnswered,
    IReadOnlyList<MarketplaceClicks> MarketplaceClicks,
    IReadOnlyDictionary<string, VisitedPageName> PageNames,
    long NewAccounts)
{
    /// <summary>Every page that was opened, as the first of a visit or later, most first.</summary>
    public IReadOnlyList<VisitedPage> OpenedPages { get; } =
    [
        .. Landings.Select(landing => new VisitedPage(landing.Path, landing.Count)).Concat(NextPages)
            .GroupBy(page => page.Path, StringComparer.Ordinal)
            .Select(page => new VisitedPage(page.Key, page.Sum(visited => visited.Count)))
            .OrderByDescending(page => page.Count).ThenBy(page => page.Path, StringComparer.Ordinal),
    ];
}
