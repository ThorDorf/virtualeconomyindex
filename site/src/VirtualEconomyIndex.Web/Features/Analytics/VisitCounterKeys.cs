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

    /// <summary>Presses on a link to eBay. It leads straight there and not through <c>/go/</c>, so the browser reports the press.</summary>
    public const string EbayPresses = "ShopPressed:eBay";

    /// <summary>Visitors who guessed tomorrow's price and came back on a later day to see the answer, once per guess.</summary>
    public const string ReturnedForAnswer = "ReturnedForAnswer";

    /// <summary>Visits by programs that pose as a browser. They are in no other number of the estimate.</summary>
    public const string LeftOutPrograms = "VisitLeftOut:Program";

    /// <summary>Visits by ourselves (<see cref="OwnVisitCookie"/>). They are in no other number of the estimate.</summary>
    public const string LeftOutOwn = "VisitLeftOut:Own";

    /// <summary><see cref="LeftOutPrograms"/> by what gave the program away.</summary>
    public static string LeftOutProgramsBy(ProgramReason reason) => LeftOutPrograms + ":" + reason;

    /// <summary>The start of every <see cref="LandedOn"/> key.</summary>
    public const string LandedPrefix = "VisitLanded:";

    /// <summary>The start of every <see cref="NextPage"/> key.</summary>
    public const string NextPrefix = "VisitNext:";

    /// <summary>Between the source and the path; neither holds it.</summary>
    public const char SourceSeparator = '|';

    /// <summary>Between the path and the mark of the choices in the address.</summary>
    public const char ChoiceSeparator = '?';

    private const int PathMaximumLength = 150;

    /// <summary>
    /// <see cref="Entries"/> by where the visitor came from and the first page. Of the query only the mark of <see cref="PageChoiceReader"/>
    /// is kept, so nothing a visitor typed can be read from it.
    /// </summary>
    public static string LandedOn(string source, string path, string choiceMark) =>
        LandedPrefix + source + SourceSeparator + Shorten(path) + (choiceMark.Length == 0 ? string.Empty : ChoiceSeparator + choiceMark);

    /// <summary>Pages that were opened from another page of this site, one by one.</summary>
    public static string NextPage(string path) => NextPrefix + Shorten(path);

    /// <summary><see cref="Pages"/> of one kind.</summary>
    public static string PagesOf(VisitPageType type) => Pages + ":" + type;

    /// <summary><see cref="Entries"/> on one kind of page.</summary>
    public static string EntriesOn(VisitPageType type) => Entries + ":" + type;

    /// <summary>Pages opened from a page of one kind: how often such a page led on to another.</summary>
    public static string OpenedFrom(VisitPageType type) => "VisitOpenedFrom:" + type;

    private static string Shorten(string path) => (path.Length > PathMaximumLength ? path[..PathMaximumLength] : path).ToLowerInvariant();
}
