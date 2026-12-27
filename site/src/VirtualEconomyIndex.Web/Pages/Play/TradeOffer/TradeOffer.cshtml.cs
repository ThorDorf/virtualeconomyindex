using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Pricing;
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

namespace VirtualEconomyIndex.Web.Pages.Play.TradeOffer;

/// <summary>
/// <c>/play/trade-offer/</c>: an offer to trade items for others, accept or decline? The page sets no cookie: the address
/// carries the round and the answers so far. An answer is posted, adds one vote and leads to the page that shows the prices.
/// </summary>
/// <remarks>A vote needs no antiforgery token, whose cookie every visitor would get: it changes nothing but a count.</remarks>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
[IgnoreAntiforgeryToken]
public sealed class TradeOfferModel(
    TradeOfferRounds rounds,
    ITradeOfferRoundStore store,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter displayFormatter,
    IItemPictureColour pictureColour,
    IItemPictureEdges pictureEdges,
    ShareCardLinks shareCardLinks,
    TomorrowPrices tomorrowPrices,
    IOptions<TradeOfferOptions> options,
    IStringLocalizer<TradeOfferModel> text) : PublicPageModel
{
    public const string PagePath = "/play/trade-offer/";
    public const string RoundParameter = "round";

    /// <summary>The key of <see cref="DailyGame"/>.</summary>
    public const string DailyGameKey = "trade-offer";

    /// <summary>The query parameter with the answers so far, one letter each.</summary>
    public const string AnswersParameter = "answers";

    /// <summary>The query parameter with all answers of the friend who shared the round.</summary>
    public const string FriendParameter = "friend";

    /// <summary>Present on the page that shows the prices of the last offer; without it the next question is shown.</summary>
    public const string ShownParameter = "shown";

    /// <summary>The form field with the answer.</summary>
    public const string ChoiceParameter = "choice";

    public const char Declined = 'a';
    public const char Accepted = 'b';

    /// <summary>Two steps are 60 degrees: the two sides never look alike.</summary>
    private const int SmallestHueDistance = 2;

    public IStringLocalizer<TradeOfferModel> Text => text;

    public int Round { get; private set; }

    /// <summary>Empty when no round could be drawn yet.</summary>
    public IReadOnlyList<TradeOfferQuestion> Questions { get; private set; } = [];

    public string Answers { get; private set; } = string.Empty;

    public string? Friend { get; private set; }

    /// <summary>Whether the prices of the last offer are shown, before the next question.</summary>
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

    /// <summary>What the accepted offers won or lost together.</summary>
    public decimal Winnings => Answers.Select((answer, position) => GainOf(position, answer)).Sum();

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

    public string ShareText => text[Winnings > 0m ? "ShareTextWon" : "ShareText", CorrectCount, Questions.Count, AmountOf(Winnings)].Value;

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

        // The smallest offer of the round: one item against one says it all in two pictures.
        Metadata.OpenGraph.Card = Questions.MinBy(question => question.Given.Items.Count + question.Received.Items.Count) is not { } offer ? null : new PageShareCard(
            text["ShareCardTitle"].Value,
            [new PageShareCardTile(offer.Given.Items[0].Item.ImageSourceUrl), new PageShareCardTile(offer.Received.Items[0].Item.ImageSourceUrl)],
            2);
        FillMetadata(isStart);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync([FromForm(Name = ChoiceParameter)] string? choice, CancellationToken cancellationToken)
    {
        if (!await TryReadAsync(cancellationToken) || Answers.Length == Questions.Count || choice is not { Length: 1 } || !AreAnswers(choice))
        {
            return NotFound();
        }

        await store.AddVoteAsync(Round, Answers.Length, choice[0] == Accepted, cancellationToken);
        Response.Headers.CacheControl = "no-store";
        return Redirect($"{AddressOf(Answers + choice)}&{ShownParameter}=1");
    }

    /// <summary>The address of this round after <paramref name="answers"/>.</summary>
    public string AddressOf(string answers) =>
        string.Create(CultureInfo.InvariantCulture, $"{PagePath}?{RoundParameter}={Round}&{AnswersParameter}={answers}{(Friend is null ? null : $"&{FriendParameter}={Friend}")}");

    /// <summary>For every answer whether it was the better one.</summary>
    public IEnumerable<bool> Outcomes(string answers)
    {
        ArgumentNullException.ThrowIfNull(answers);
        return answers.Select((answer, position) => (answer == Accepted) == Questions[position].Gain > 0m);
    }

    /// <summary>What an answer won or lost: nothing when the offer was declined.</summary>
    public decimal GainOf(int position, char answer) => answer == Accepted ? Questions[position].Gain : 0m;

    public string PriceOf(decimal amount) => displayFormatter.FormatPrice(amount);

    /// <summary>An amount without its sign, for texts that say whether it was won or lost.</summary>
    public string AmountOf(decimal amount) => displayFormatter.FormatPrice(Math.Abs(amount));

    /// <summary>What the accepted offers have brought so far, as the bar shows it; nothing before the first.</summary>
    public string PurseOf(decimal amount) => amount == 0m ? string.Empty : SignedAmountOf(amount);

    public string SignedAmountOf(decimal amount) => displayFormatter.FormatSignedAmount(amount);

    /// <summary>The words between the two sides after an answer.</summary>
    public string OutcomeOf(TradeOfferQuestion question, char answer)
    {
        ArgumentNullException.ThrowIfNull(question);
        var isGood = question.Gain > 0m;
        return text[answer == Accepted ? (isGood ? "Won" : "Lost") : (isGood ? "Missed" : "Saved"), AmountOf(question.Gain)].Value;
    }

    /// <summary>The answer in one line, for a screen reader.</summary>
    public string AnswerOf(TradeOfferQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        return text["Answer", PriceOf(question.Given.Value), PriceOf(question.Received.Value)].Value;
    }

    /// <summary>The share of the votes a side got, or null while the offer has too few of them.</summary>
    public int? VoteShareOf(TradeOfferQuestion question, TradeOfferSide side)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(side);
        var total = question.Given.VoteCount + question.Received.VoteCount;
        return total < options.Value.MinimumVoteCount ? null : (int)Math.Round(100m * side.VoteCount / total, MidpointRounding.AwayFromZero);
    }

    public HigherOrLowerPicture PictureOf(HigherOrLowerItemReadModel item, int size)
    {
        ArgumentNullException.ThrowIfNull(item);
        return new HigherOrLowerPicture(item.ImageSourceUrl, pictureEdges.GetBox(item.ImageSourceUrl).ToViewBox(size), size);
    }

    /// <summary>The hue steps 0 to 11 of the two sides: the colours of their dearest items, the second moved on where it is too close.</summary>
    public (int Given, int Received) HuesOf(TradeOfferQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        var given = HueOf(question.Given.Items[0].Item);
        var received = HueOf(question.Received.Items[0].Item);
        return (given, Distance(given, received) >= SmallestHueDistance ? received : (given + ItemTintColour.HueCount / 2) % ItemTintColour.HueCount);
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
        var played = Questions.SelectMany(question => question.Given.Items.Concat(question.Received.Items).Select(entry => entry.Item.VariantIdentifier)).ToList();
        return await tomorrowPrices.GetRoundAsync(DailyGameKey, isNewest ? tomorrowPrices.Today : day, null, played, cancellationToken);
    }

    private int HueOf(HigherOrLowerItemReadModel item) => pictureColour.GetHueStep(item.ImageSourceUrl) ?? item.VariantIdentifier % ItemTintColour.HueCount;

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

    private bool AreAnswers(string answers) => answers.Length <= Questions.Count && answers.All(answer => answer is Declined or Accepted);

    private void FillMetadata(bool isStart)
    {
        this.SetPageType(HigherOrLowerModel.PageType);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text["PageTitle"].Value);
        Metadata.Description = text["PageDescription"].Value;
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = isStart && Questions.Count > 0 ? IndexState.Indexable : IndexState.NoIndex;
        if (Friend is not null && shareCardLinks.ForTradeOffer(HigherOrLowerResult.Write(Outcomes(Friend))) is { } cardPath)
        {
            Metadata.OpenGraph.ImagePath = cardPath;
            Metadata.OpenGraph.ImageAlternativeText = text["FriendCardText", Outcomes(Friend).Count(isRight => isRight), Questions.Count].Value;
        }

        Metadata.Breadcrumb = [new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"), new BreadcrumbEntry(text["Name"].Value, null)];
        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
    }
}
