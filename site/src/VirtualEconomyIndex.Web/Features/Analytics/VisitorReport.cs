namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>The visitors of some days, without anything about one person.</summary>
/// <param name="Visits">The estimated number of visits.</param>
/// <param name="VisitsBefore">The same for as many days before.</param>
/// <param name="Pages">Pages opened in those visits.</param>
/// <param name="ProgramVisits">Visits left out because a program made them.</param>
/// <param name="OwnVisits">Visits left out because we made them.</param>
/// <param name="Landings">The visits by source and first page.</param>
/// <param name="NextPages">The pages opened from another page of the site.</param>
/// <param name="GamesStarted">Price games in which a first answer was given.</param>
/// <param name="QuestionsAnswered">Questions of price games that were answered.</param>
/// <param name="MarketplaceClicks">Clicks to a marketplace.</param>
/// <param name="NewAccounts">Accounts made.</param>
public sealed record VisitorReport(
    long Visits,
    long VisitsBefore,
    long Pages,
    long ProgramVisits,
    long OwnVisits,
    IReadOnlyList<VisitorLanding> Landings,
    IReadOnlyList<VisitedPage> NextPages,
    long GamesStarted,
    long QuestionsAnswered,
    long MarketplaceClicks,
    long NewAccounts);
