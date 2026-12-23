namespace VirtualEconomyIndex.Web.Features.Analytics;

/// <summary>
/// The source keys of <c>visit_counters</c> behind the visit estimate. Pages per visit is about <see cref="Pages"/> divided by
/// <see cref="Entries"/>.
/// </summary>
public static class VisitCounterKeys
{
    /// <summary>Pages a person opened. A page opened from itself, such as the next question of a game, is not another page.</summary>
    public const string Pages = "VisitPages";

    /// <summary>Those pages that were not opened from another page of this site: about the number of visits.</summary>
    public const string Entries = "VisitEntries";

    /// <summary>Games in which a first answer was given.</summary>
    public const string GamesStarted = "GamesStarted";

    /// <summary>Questions of a game that were answered.</summary>
    public const string QuestionsAnswered = "QuestionsAnswered";

    /// <summary>Visitors who guessed tomorrow's price and came back on a later day to see the answer, once per guess.</summary>
    public const string ReturnedForAnswer = "ReturnedForAnswer";

    /// <summary><see cref="Pages"/> of one kind.</summary>
    public static string PagesOf(VisitPageType type) => Pages + ":" + type;

    /// <summary><see cref="Entries"/> on one kind of page.</summary>
    public static string EntriesOn(VisitPageType type) => Entries + ":" + type;

    /// <summary>Pages opened from a page of one kind: how often such a page led on to another.</summary>
    public static string OpenedFrom(VisitPageType type) => "VisitOpenedFrom:" + type;
}
