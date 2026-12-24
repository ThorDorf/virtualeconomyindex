namespace VirtualEconomyIndex.Web.Pages.Owner.Status;

/// <summary>Counted page views of one day with the visit estimate of that day.</summary>
/// <param name="Date">The day.</param>
/// <param name="Count">Every counted page view.</param>
/// <param name="VisitEntries">The estimated number of visits.</param>
/// <param name="VisitPages">The pages opened in those visits.</param>
/// <param name="GamesStarted">Games in which a first answer was given.</param>
/// <param name="QuestionsAnswered">Questions answered in games.</param>
/// <param name="ReturnedForAnswer">Visitors who came back on a later day for the answer to their guess.</param>
public sealed record PageViewRow(DateOnly Date, long Count, long VisitEntries = 0, long VisitPages = 0, long GamesStarted = 0, long QuestionsAnswered = 0, long ReturnedForAnswer = 0)
{
    /// <summary>The estimated pages per visit, or null without a visit.</summary>
    public double? PagesPerVisit => VisitEntries == 0 ? null : (double)VisitPages / VisitEntries;
}
