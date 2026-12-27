using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Writers;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Play.ThisOrThat;

/// <summary>
/// <c>/play/this-or-that/</c>: two items for nearly the same money, which one sold more? The page sets no cookie: the address
/// carries the round and the answers so far. An answer is posted, adds one vote and leads to the page that shows the sales.
/// </summary>
/// <remarks>A vote needs no antiforgery token, whose cookie every visitor would get: it changes nothing but a count.</remarks>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
[IgnoreAntiforgeryToken]
public sealed class ThisOrThatModel(
    ThisOrThatRounds rounds,
    IThisOrThatRoundStore store,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter displayFormatter,
    IItemPictureColour pictureColour,
    IItemPictureEdges pictureEdges,
    ShareCardLinks shareCardLinks,
    TomorrowPrices tomorrowPrices,
    IOptions<ThisOrThatOptions> options,
    IStringLocalizer<ThisOrThatModel> text) : PublicPageModel
{
    public const string PagePath = "/play/this-or-that/";
    public const string RoundParameter = "round";

    /// <summary>The key of <see cref="DailyGame"/>.</summary>
    public const string DailyGameKey = "this-or-that";

    /// <summary>The query parameter with the answers so far, one letter each.</summary>
    public const string AnswersParameter = "answers";

    /// <summary>The query parameter with all answers of the friend who shared the round.</summary>
    public const string FriendParameter = "friend";

    /// <summary>Present on the page that shows the sales behind the last answer; without it the next question is shown.</summary>
    public const string ShownParameter = "shown";

    /// <summary>The form field with the answer.</summary>
    public const string ChoiceParameter = "choice";
    public const char First = 'a';
    public const char Second = 'b';

    /// <summary>Two steps are 60 degrees: the two halves never look alike.</summary>
    private const int SmallestHueDistance = 2;

    public IStringLocalizer<ThisOrThatModel> Text => text;

    public int Round { get; private set; }

    /// <summary>Empty when no round could be drawn yet.</summary>
    public IReadOnlyList<ThisOrThatQuestion> Questions { get; private set; } = [];

    public string Answers { get; private set; } = string.Empty;

    public string? Friend { get; private set; }

    /// <summary>Whether the last answer is shown with the sales, before the next question.</summary>
    public bool IsShown { get; private set; }

    public bool IsFinished => !IsShown && Answers.Length == Questions.Count;

    /// <summary>The question on the screen.</summary>
    public int Position => IsShown ? Answers.Length - 1 : Answers.Length;

    public int CorrectCount => Outcomes(Answers).Count(isRight => isRight);

    /// <summary>The next round, or null after the oldest.</summary>
    public string? NextRoundPath { get; private set; }

    /// <summary>The hour (Coordinated Universal Time) at which the rounds of a day start.</summary>
    public int NewRoundHourUtc => tomorrowPrices.NextRoundAtUtc.Hour;

    /// <summary>Set on the result of a round of today, or of yesterday for a visitor who played past the hour of the new round.</summary>
    public DailyRound? Daily { get; private set; }

    public string SalesUntilText => displayFormatter.FormatDate(new DateTimeOffset(Questions[0].SalesUntil.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));

    public int SaleDayCount => options.Value.SaleDayCount;

    /// <summary>The words under the score.</summary>
    public string Verdict
    {
        get
        {
            if (Friend is not null)
            {
                var friendCount = Outcomes(Friend).Count(isRight => isRight);
                return text[CorrectCount == friendCount ? "FriendTied" : CorrectCount > friendCount ? "FriendBeaten" : "FriendAhead", friendCount].Value;
            }

            return text[((decimal)CorrectCount / Questions.Count) switch { 1m => "VerdictPerfect", >= 0.8m => "VerdictGood", >= 0.5m => "VerdictFair", _ => "VerdictPoor" }].Value;
        }
    }

    public string ShareText => text["ShareText", CorrectCount, Questions.Count].Value;

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var isStart = !Request.Query.ContainsKey(RoundParameter) && !Request.Query.ContainsKey(AnswersParameter);
        if (isStart)
        {
            Round = await rounds.GetDailyAsync(cancellationToken) ?? 0;
            Questions = Round == 0 ? [] : await store.GetAsync(Round, cancellationToken);
        }
        else
        {
            // Each position of a round is asked for about once: never store them.
            if (HttpContext.Features.Get<IOutputCacheFeature>() is { } outputCache)
            {
                outputCache.Context.AllowCacheStorage = false;
            }

            if (!await TryReadAsync(cancellationToken))
            {
                return NotFound();
            }

            IsShown = Request.Query.ContainsKey(ShownParameter) && Answers.Length > 0;
        }

        if (!IsShown && Answers.Length > 0)
        {
            HttpContext.AddVisitEvent(VisitCounterKeys.QuestionsAnswered);
            if (Answers.Length == 1)
            {
                HttpContext.AddVisitEvent(VisitCounterKeys.GamesStarted);
            }
        }

        if (Questions.Count > 0 && IsFinished)
        {
            Daily = await ReadDailyRoundAsync(cancellationToken);
            NextRoundPath = await rounds.GetNextAsync(Round, cancellationToken) is { } next ? $"{PagePath}?{RoundParameter}={next}" : null;
        }

        Metadata.OpenGraph.Card = Questions.Count == 0 ? null : new PageShareCard(
            text["ShareCardTitle"].Value,
            [new PageShareCardTile(Questions[0].First.Item.ImageSourceUrl), new PageShareCardTile(Questions[0].Second.Item.ImageSourceUrl)],
            2);
        FillMetadata(isStart);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromForm(Name = ChoiceParameter)] string? choice, CancellationToken cancellationToken)
    {
        if (!await TryReadAsync(cancellationToken) || Answers.Length == Questions.Count || choice is not { Length: 1 } || choice[0] is not (First or Second))
        {
            return NotFound();
        }

        await store.AddVoteAsync(Round, Answers.Length, choice[0] == First, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Redirect($"{AddressOf(Answers + choice)}&{ShownParameter}=1");
    }

    /// <summary>The address of this round after <paramref name="answers"/>.</summary>
    public string AddressOf(string answers) =>
        string.Create(CultureInfo.InvariantCulture, $"{PagePath}?{RoundParameter}={Round}&{AnswersParameter}={answers}{(Friend is null ? null : $"&{FriendParameter}={Friend}")}");

    /// <summary>For every answer whether the item that sold more was chosen.</summary>
    public IEnumerable<bool> Outcomes(string answers)
    {
        ArgumentNullException.ThrowIfNull(answers);
        return answers.Select((answer, position) => (answer == First) == IsFirstSoldMore(Questions[position]));
    }

    /// <summary>How far the item that sold more is ahead, such as "10 times as many" and "40% more".</summary>
    public string HowMuchMore(ThisOrThatQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        var more = Math.Max(question.First.SaleCount, question.Second.SaleCount);
        var less = Math.Max(1, Math.Min(question.First.SaleCount, question.Second.SaleCount));
        var ratio = (decimal)more / less;
        return ratio >= 2m
            ? Text["TimesAsMany", Math.Floor(ratio).ToString("N0", CultureInfo.InvariantCulture)]
            : Text["PercentMore", Math.Floor((ratio - 1m) * 100m).ToString("N0", CultureInfo.InvariantCulture)];
    }

    public static bool IsFirstSoldMore(ThisOrThatQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        return question.First.SaleCount > question.Second.SaleCount;
    }

    /// <summary>The answer in one line, for a screen reader.</summary>
    public static string AnswerOf(ThisOrThatQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        return string.Join(", ", new[] { question.First, question.Second }.Select(side => string.Create(CultureInfo.InvariantCulture, $"{HigherOrLowerItemName.Of(side.Item).Full}: {side.SaleCount:N0}")));
    }

    public string PriceOf(ThisOrThatSide side)
    {
        ArgumentNullException.ThrowIfNull(side);
        return displayFormatter.FormatPrice(side.Item.ClosePrice);
    }

    /// <summary>The share of the votes a side got, or null while the question has too few of them.</summary>
    public int? VoteShareOf(ThisOrThatQuestion question, ThisOrThatSide side)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(side);
        var total = question.First.VoteCount + question.Second.VoteCount;
        if (total < options.Value.MinimumVoteCount)
        {
            return null;
        }

        var ofFirst = (int)Math.Round(100m * question.First.VoteCount / total, MidpointRounding.AwayFromZero);
        return ReferenceEquals(side, question.First) ? ofFirst : 100 - ofFirst;
    }

    public HigherOrLowerPicture PictureOf(ThisOrThatSide side, int size)
    {
        ArgumentNullException.ThrowIfNull(side);
        return new HigherOrLowerPicture(side.Item.ImageSourceUrl, pictureEdges.GetBox(side.Item.ImageSourceUrl).ToViewBox(size), size);
    }

    /// <summary>The hue steps 0 to 11 of the two halves: the colours of the pictures, the second moved on where it is too close.</summary>
    public (int First, int Second) HuesOf(ThisOrThatQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        var first = HueOf(question.First);
        var second = HueOf(question.Second);
        var distance = (second - first + ItemTintColour.HueCount) % ItemTintColour.HueCount;
        second += distance switch
        {
            0 or 1 => SmallestHueDistance - distance,
            ItemTintColour.HueCount - 1 => 1 - SmallestHueDistance,
            _ => 0,
        };
        return (first, (second + ItemTintColour.HueCount) % ItemTintColour.HueCount);
    }

    private async Task<DailyRound?> ReadDailyRoundAsync(CancellationToken cancellationToken)
    {
        var day = DailyRounds.DayOf(Round);
        var isNewest = await rounds.GetDailyAsync(cancellationToken) is { } daily && DailyRounds.DayOf(daily) == day;
        var played = Questions.SelectMany(question => new[] { question.First.Item.VariantIdentifier, question.Second.Item.VariantIdentifier }).ToList();
        return await tomorrowPrices.GetRoundAsync(DailyGameKey, isNewest ? tomorrowPrices.Today : day, null, played, cancellationToken);
    }

    private int HueOf(ThisOrThatSide side) => pictureColour.GetHueStep(side.Item.ImageSourceUrl) ?? side.Item.VariantIdentifier % ItemTintColour.HueCount;

    private async Task<bool> TryReadAsync(CancellationToken cancellationToken)
    {
        if (!int.TryParse(Request.Query[RoundParameter], NumberStyles.None, CultureInfo.InvariantCulture, out var round))
        {
            return false;
        }

        Round = round;
        Questions = await store.GetAsync(round, cancellationToken);
        Answers = Request.Query[AnswersParameter].ToString();
        var friend = Request.Query[FriendParameter].ToString();
        Friend = friend.Length == Questions.Count && AreAnswers(friend) ? friend : null;
        return Questions.Count > 0 && Answers.Length <= Questions.Count && AreAnswers(Answers);
    }

    private static bool AreAnswers(string answers) => answers.All(answer => answer is First or Second);

    private void FillMetadata(bool isStart)
    {
        this.SetPageType(HigherOrLowerModel.PageType);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription"].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = isStart && Questions.Count > 0 ? IndexState.Indexable : IndexState.NoIndex;
        if (Friend is not null && shareCardLinks.ForThisOrThat(HigherOrLowerResult.Write(Outcomes(Friend))) is { } cardPath)
        {
            Metadata.OpenGraph.ImagePath = cardPath;
            Metadata.OpenGraph.ImageAlternativeText = text["FriendCardText", Outcomes(Friend).Count(isRight => isRight), Questions.Count].Value;
        }

        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Name"].Value, null)];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
    }
}
