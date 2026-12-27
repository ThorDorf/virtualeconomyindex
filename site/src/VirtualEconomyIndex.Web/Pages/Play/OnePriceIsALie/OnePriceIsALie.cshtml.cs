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

namespace VirtualEconomyIndex.Web.Pages.Play.OnePriceIsALie;

/// <summary>
/// <c>/play/one-price-is-a-lie/</c>: four items with their prices, of which one is wrong. The page sets no cookie: the address
/// carries the round and the answers so far. An answer is posted, adds one vote and leads to the page that shows the real price.
/// </summary>
/// <remarks>A vote needs no antiforgery token, whose cookie every visitor would get: it changes nothing but a count.</remarks>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
[IgnoreAntiforgeryToken]
public sealed class OnePriceIsALieModel(
    OnePriceIsALieRounds rounds,
    IOnePriceIsALieRoundStore store,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter displayFormatter,
    IItemPictureColour pictureColour,
    IItemPictureEdges pictureEdges,
    ShareCardLinks shareCardLinks,
    TomorrowPrices tomorrowPrices,
    IOptions<OnePriceIsALieOptions> options,
    IStringLocalizer<OnePriceIsALieModel> text) : PublicPageModel
{
    public const string PagePath = "/play/one-price-is-a-lie/";
    public const string RoundParameter = "round";

    /// <summary>The key of <see cref="DailyGame"/>.</summary>
    public const string DailyGameKey = "one-price-is-a-lie";

    /// <summary>The query parameter with the answers so far, one letter each.</summary>
    public const string AnswersParameter = "answers";

    /// <summary>The query parameter with all answers of the friend who shared the round.</summary>
    public const string FriendParameter = "friend";

    /// <summary>Present on the page that shows the lie of the last question; without it the next question is shown.</summary>
    public const string ShownParameter = "shown";

    /// <summary>The form field with the answer.</summary>
    public const string ChoiceParameter = "choice";

    /// <summary>The letter of the first item of a question; the next ones follow in the alphabet.</summary>
    public const char FirstLetter = 'a';

    /// <summary>Two steps are 60 degrees: no two of the items look alike.</summary>
    private const int SmallestHueDistance = 2;

    public IStringLocalizer<OnePriceIsALieModel> Text => text;

    public int Round { get; private set; }

    /// <summary>Empty when no round could be drawn yet.</summary>
    public IReadOnlyList<IReadOnlyList<OnePriceIsALieChoice>> Questions { get; private set; } = [];

    public string Answers { get; private set; } = string.Empty;

    public string? Friend { get; private set; }

    /// <summary>Whether the lie of the last answer is shown, before the next question.</summary>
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

    public string DayText => displayFormatter.FormatDate(new DateTimeOffset(DailyRounds.DayOf(Round).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));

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
            text["Name"].Value,
            Questions[0].Select(choice => displayFormatter.Priced(choice.Item.ImageSourceUrl, choice.ShownPrice, choice.CurrencyCode)),
            Questions[0].Count);
        FillMetadata(isStart);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromForm(Name = ChoiceParameter)] string? choice, CancellationToken cancellationToken)
    {
        if (!await TryReadAsync(cancellationToken) || Answers.Length == Questions.Count || choice is not { Length: 1 } || !IsAnswer(choice[0], Answers.Length))
        {
            return NotFound();
        }

        await store.AddVoteAsync(Round, Answers.Length, choice[0] - FirstLetter, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Redirect($"{AddressOf(Answers + choice)}&{ShownParameter}=1");
    }

    /// <summary>The address of this round after <paramref name="answers"/>.</summary>
    public string AddressOf(string answers) =>
        string.Create(CultureInfo.InvariantCulture, $"{PagePath}?{RoundParameter}={Round}&{AnswersParameter}={answers}{(Friend is null ? null : $"&{FriendParameter}={Friend}")}");

    /// <summary>For every answer whether the lie was found.</summary>
    public IEnumerable<bool> Outcomes(string answers)
    {
        ArgumentNullException.ThrowIfNull(answers);
        return answers.Select((answer, position) => Questions[position][answer - FirstLetter].IsLie);
    }

    public static char LetterOf(int slot) => (char)(FirstLetter + slot);

    public string ShownPriceOf(OnePriceIsALieChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return displayFormatter.FormatCompactPrice(choice.ShownPrice, choice.CurrencyCode);
    }

    public string TruePriceOf(OnePriceIsALieChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return displayFormatter.FormatCompactPrice(choice.Item.ClosePrice, choice.CurrencyCode);
    }

    /// <summary>The share of the votes an item got, or null while the question has too few of them.</summary>
    public int? VoteShareOf(IReadOnlyList<OnePriceIsALieChoice> question, OnePriceIsALieChoice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);
        var total = question.Sum(other => other.VoteCount);
        return total < options.Value.MinimumVoteCount ? null : (int)Math.Round(100m * choice.VoteCount / total, MidpointRounding.AwayFromZero);
    }

    public HigherOrLowerPicture PictureOf(OnePriceIsALieChoice choice, int size)
    {
        ArgumentNullException.ThrowIfNull(choice);
        return new HigherOrLowerPicture(choice.Item.ImageSourceUrl, pictureEdges.GetBox(choice.Item.ImageSourceUrl).ToViewBox(size), size);
    }

    /// <summary>The hue steps 0 to 11 of the items: the colours of their pictures, each moved on until it is far enough from those before it.</summary>
    public IReadOnlyList<int> HuesOf(IReadOnlyList<OnePriceIsALieChoice> question)
    {
        ArgumentNullException.ThrowIfNull(question);
        var hues = new List<int>(question.Count);
        foreach (var choice in question)
        {
            var own = HueOf(choice);
            hues.Add(Enumerable.Range(0, ItemTintColour.HueCount)
                .Select(step => (own + step) % ItemTintColour.HueCount)
                .FirstOrDefault(hue => hues.TrueForAll(other => Distance(hue, other) >= SmallestHueDistance), own));
        }

        return hues;
    }

    private static int Distance(int hue, int other)
    {
        var steps = Math.Abs(hue - other);
        return Math.Min(steps, ItemTintColour.HueCount - steps);
    }

    private async Task<DailyRound?> ReadDailyRoundAsync(CancellationToken cancellationToken)
    {
        var day = DailyRounds.DayOf(Round);
        var isNewest = await rounds.GetDailyAsync(cancellationToken) is { } daily && DailyRounds.DayOf(daily) == day;
        var played = Questions.SelectMany(question => question.Select(choice => choice.Item.VariantIdentifier)).ToList();
        return await tomorrowPrices.GetRoundAsync(DailyGameKey, isNewest ? tomorrowPrices.Today : day, null, played, cancellationToken);
    }

    private int HueOf(OnePriceIsALieChoice choice) => pictureColour.GetHueStep(choice.Item.ImageSourceUrl) ?? choice.Item.VariantIdentifier % ItemTintColour.HueCount;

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
        return Questions.Count > 0 && AreAnswers(Answers);
    }

    private bool AreAnswers(string answers) => answers.Length <= Questions.Count && answers.Select(IsAnswer).All(isAnswer => isAnswer);

    private bool IsAnswer(char answer, int position) => answer >= FirstLetter && answer < LetterOf(Questions[position].Count);

    private void FillMetadata(bool isStart)
    {
        this.SetPageType(HigherOrLowerModel.PageType);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription"].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = isStart && Questions.Count > 0 ? IndexState.Indexable : IndexState.NoIndex;
        if (Friend is not null && shareCardLinks.ForOnePriceIsALie(HigherOrLowerResult.Write(Outcomes(Friend))) is { } cardPath)
        {
            Metadata.OpenGraph.ImagePath = cardPath;
            Metadata.OpenGraph.ImageAlternativeText = text["FriendCardText", Outcomes(Friend).Count(isRight => isRight), Questions.Count].Value;
        }

        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Name"].Value, null)];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
    }
}
