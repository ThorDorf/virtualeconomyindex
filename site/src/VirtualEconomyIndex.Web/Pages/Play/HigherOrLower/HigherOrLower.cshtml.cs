using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
using VirtualEconomyIndex.Web.Pages.Play.TomorrowPrice;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Metadata;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.Core;

namespace VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;

/// <summary>
/// <c>/play/higher-or-lower/</c> and <c>/play/higher-or-lower-{gameSlug}/</c>: does the next item cost more or less? (WEB-060). The page keeps no state on the server and
/// sets no cookie: the address of a question carries the day of the prices, the number of a free game and the answers so
/// far. The bare address of an economy starts its daily round and is its only indexable one.
/// </summary>
[OutputCache(PolicyName = OutputCachePolicyNames.Tool)]
public sealed class HigherOrLowerModel(
    HigherOrLowerRoundReader roundReader,
    HigherOrLowerGames games,
    IGameListQuery gameListQuery,
    IGameShowpieceQuery gameShowpieceQuery,
    IPagePatternBuilder pagePatternBuilder,
    IWebPageNodeBuilder webPageNodeBuilder,
    IDisplayFormatter displayFormatter,
    IItemPictureColour pictureColour,
    IItemPictureEdges pictureEdges,
    ShareCardLinks shareCardLinks,
    TomorrowPrices tomorrowPrices,
    IOptions<HigherOrLowerOptions> options,
    IStringLocalizer<HigherOrLowerModel> text) : PublicPageModel
{
    /// <summary>The query parameter with the day of the prices, such as <c>2026-12-21</c>.</summary>
    public const string RoundParameter = "round";

    /// <summary>The query parameter with the number of a free game; absent in the daily round, which is the same for everybody.</summary>
    public const string GameParameter = "game";

    /// <summary>The query parameter with the answers so far, one letter each.</summary>
    public const string AnswersParameter = "answers";

    /// <summary>The query parameter with the result of the friend who shared the round, as <see cref="HigherOrLowerResult"/> writes it.</summary>
    public const string FriendParameter = "friend";

    /// <summary>
    /// Opens the address of a shared result. The robots file lets previews of links read an address that starts with it, and
    /// the visitor numbers show how many people a shared result brings.
    /// </summary>
    public const string SourceParameter = "utm_source";

    /// <summary>The value of <see cref="SourceParameter"/>.</summary>
    public const string SharedResultSource = "shared-result";

    /// <summary>The value of the layout's page type; the table of <see cref="WebPageTypes"/> has no row for games yet.</summary>
    public const string PageType = "Play";


    /// <summary>The key of <see cref="DailyGame"/>.</summary>
    public const string DailyGameKey = "higher-or-lower";

    /// <summary>The two values of <c>says</c> in <see cref="OnGetAnswerAsync"/>.</summary>
    public const string SaysMore = "more";
    public const string SaysLess = "less";

    /// <summary>Two steps are 60 degrees: the two halves never look alike.</summary>
    private const int SmallestHueDistance = 2;
    private const string RoundFormat = "yyyy-MM-dd";
    private const string RightSymbol = "🟩";
    private const string WrongSymbol = "🟥";

    /// <summary>A price with more characters is printed smaller.</summary>
    public const int LongPriceLength = 11;

    /// <summary>The address of the daily round for the items of this page.</summary>
    public string PagePath { get; private set; } = HigherOrLowerPaths.Default;

    /// <summary>The slug of the game whose items are compared.</summary>
    public string GameSlug { get; private set; } = string.Empty;

    /// <summary>The other games that can be played.</summary>
    public IReadOnlyList<HigherOrLowerPlayableGame> OtherGames { get; private set; } = [];

    /// <summary><see cref="OtherGames"/> as tiles, each with an item of its game; only filled where they are shown, before and after a round.</summary>
    public IReadOnlyList<ItemGraphTileContent> OtherGameTiles { get; private set; } = [];

    /// <summary>The name of the game in the heading; null on the page of the default game.</summary>
    public string? GameName { get; private set; }

    /// <summary>Where the visitor stands, or null when there are not enough items for a round.</summary>
    public HigherOrLowerProgress? Progress { get; private set; }

    /// <summary>The day of the prices as the address carries it.</summary>
    public string Round { get; private set; } = string.Empty;

    /// <summary>The number of the free game, or null in the daily round.</summary>
    public int? FreeGameNumber { get; private set; }

    /// <summary>The day of the prices, formatted for display.</summary>
    public string PriceDateText { get; private set; } = string.Empty;

    /// <summary>The address of a new free game on the same prices.</summary>
    public string FreeGamePath { get; private set; } = string.Empty;

    /// <summary>The words sent with the link of a finished round.</summary>
    public string ShareText { get; private set; } = string.Empty;

    /// <summary>The finished round as its link carries it; empty before the end.</summary>
    public string SharedResult { get; private set; } = string.Empty;

    /// <summary>The result of the friend whose link the visitor opened, or null.</summary>
    public IReadOnlyList<bool>? FriendResult { get; private set; }

    /// <summary>The hue step 0 to 11 of the ground of each item: the colour of its picture, moved on where it is too close to the item before.</summary>
    public IReadOnlyList<int> Hues { get; private set; } = [];

    /// <summary>The hour (Coordinated Universal Time) at which the rounds of a day start.</summary>
    public int NewRoundHourUtc => tomorrowPrices.NextRoundAtUtc.Hour;

    /// <summary>Set on the result of a round of today, or of yesterday for a visitor who played past the hour of the new round.</summary>
    public DailyRound? Daily { get; private set; }

    public IStringLocalizer<HigherOrLowerModel> Text => text;

    public async Task<IActionResult> OnGetAsync([FromRoute] string? gameSlug, CancellationToken cancellationToken)
    {
        var defaultSlug = options.Value.GameSlug;
        if (gameSlug == defaultSlug)
        {
            return RedirectPermanent(HigherOrLowerPaths.Default + Request.QueryString);
        }

        GameSlug = gameSlug ?? defaultSlug;
        if (!options.Value.Games.ContainsKey(GameSlug))
        {
            return NotFound();
        }

        PagePath = HigherOrLowerPaths.For(GameSlug, defaultSlug);
        var game = (await gameListQuery.GetAsync(cancellationToken)).Games.FirstOrDefault(entry => entry.Slug == GameSlug);
        var gameName = game?.Name ?? GameSlug;
        GameName = GameSlug == defaultSlug ? null : gameName;
        var shortName = game?.ShortName ?? GameSlug;
        ViewData[LayoutViewDataKeys.CurrentGameSlug] = GameSlug;

        var isStart = !Request.Query.ContainsKey(RoundParameter)
            && !Request.Query.ContainsKey(GameParameter)
            && !Request.Query.ContainsKey(AnswersParameter);
        DateOnly? requestedPriceDate = null;
        if (!isStart)
        {
            // There are thousands of positions in a round, and each is asked for about once: never store them.
            if (HttpContext.Features.Get<IOutputCacheFeature>() is { } outputCache)
            {
                outputCache.Context.AllowCacheStorage = false;
            }

            if (!TryReadRound(out var priceDate, out var freeGameNumber))
            {
                return NotFound();
            }

            requestedPriceDate = priceDate;
            FreeGameNumber = freeGameNumber;
        }

        var isPlayable = requestedPriceDate is null
            || (requestedPriceDate >= roundReader.OldestPriceDate && requestedPriceDate <= roundReader.FirstRoundDate);
        var round = isPlayable ? await roundReader.ReadAsync(GameSlug, requestedPriceDate, FreeGameNumber, cancellationToken) : null;
        if (!isPlayable || (round is null && requestedPriceDate == roundReader.FirstRoundDate))
        {
            // An old link to a round that is over, or a day that has no round yet: play the newest round.
            Response.Headers.CacheControl = "no-store";
            return Redirect(PagePath);
        }

        if (round is not null)
        {
            var answers = Request.Query[AnswersParameter].ToString();
            Progress = HigherOrLowerProgress.Create(round.Items, answers);
            Hues = ChooseHues(round.Items);
            SetPriceDate(round);
        }

        FriendResult = !isStart ? HigherOrLowerResult.TryRead(Request.Query[FriendParameter], options.Value.QuestionCount) : null;

        if (Progress is null && !isStart)
        {
            return NotFound();
        }

        if (Progress is { IsFinished: true })
        {
            SharedResult = HigherOrLowerResult.Write(Progress.Outcomes);
            ShareText = CreateShareText(Progress, gameName);
            Daily = await ReadDailyRoundAsync(round!, cancellationToken);
        }

        // The script fetches the pages behind both answers ahead; such a request says that the question before it was reached.
        var answeredCount = (Progress?.AnswerCount ?? 0) - (Request.Headers.ContainsKey(VisitEstimator.ShownByScriptHeader) ? 1 : 0);
        if (answeredCount > 0)
        {
            HttpContext.AddVisitEvent(VisitCounterKeys.QuestionsAnswered);
            if (answeredCount == 1)
            {
                HttpContext.AddVisitEvent(VisitCounterKeys.GamesStarted);
            }
        }

        var playableGames = await games.GetPlayableAsync(cancellationToken);
        OtherGames = [.. playableGames.Where(playable => playable.GameSlug != GameSlug)];
        if (OtherGames.Count > 0 && Progress is { AnswerCount: 0 } or { IsFinished: true })
        {
            var pictures = (await gameShowpieceQuery.GetAsync(cancellationToken)).ToDictionary(showpiece => showpiece.GameSlug, showpiece => showpiece.ImageSourceUrl);
            OtherGameTiles = [.. OtherGames.Select(other =>
            {
                var picture = pictures.GetValueOrDefault(other.GameSlug);
                return new ItemGraphTileContent(other.Name, other.Path, picture, pictureColour.GetHueStep(picture, other.GameSlug), Caption: string.Empty);
            })];
        }

        // Both prices of the first question of a round: the second one is what the player guesses.
        Metadata.OpenGraph.Card = Progress is null ? null : new PageShareCard(
            text["ShareCardTitle"].Value,
            Progress.Items.Take(2).Select((item, position) => new PageShareCardTile(item.ImageSourceUrl, position == 0 ? displayFormatter.FormatCardPrice(item.ClosePrice) : "?")),
            2);
        FillMetadata(isStart, shortName, gameName);
        return Page();
    }

    /// <summary>
    /// The answer to the question of an earlier day, for <c>daily-game.js</c>. The browser sends what it kept: the item, the day of
    /// the price and what the visitor said. Nothing of it is stored here. No content while there is no answer yet.
    /// </summary>
    public async Task<IActionResult> OnGetAnswerAsync([FromRoute] string? gameSlug, [FromQuery] int item, [FromQuery] string? says, [FromQuery] bool first, CancellationToken cancellationToken)
    {
        if (HttpContext.Features.Get<IOutputCacheFeature>() is { } outputCache)
        {
            outputCache.Context.AllowCacheStorage = false;
        }

        Response.Headers.CacheControl = "no-store";
        if (!TryReadRound(out var priceDate, out _) || says is not (SaysMore or SaysLess))
        {
            return NotFound();
        }

        if (await tomorrowPrices.GetAnswerAsync(gameSlug ?? options.Value.GameSlug, item, priceDate, says == SaysMore, cancellationToken) is not { } answer)
        {
            return new NoContentResult();
        }

        if (first)
        {
            HttpContext.AddVisitEvent(VisitCounterKeys.ReturnedForAnswer);
        }

        return Partial("~/Pages/Play/TomorrowPrice/_TomorrowPriceAnswer.cshtml", answer);
    }

    /// <summary>What a panel shows of the item at <paramref name="position"/> of the round; never its price.</summary>
    public HigherOrLowerPicture CreatePicture(int position, int size)
    {
        var item = Progress!.Items[position];
        return new HigherOrLowerPicture(item.ImageSourceUrl, pictureEdges.GetBox(item.ImageSourceUrl).ToViewBox(size), size, options.Value.Games[GameSlug].PicturesHaveBackground);
    }

    /// <summary>The price as the panel prints it.</summary>
    public string PriceOf(HigherOrLowerItemReadModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return displayFormatter.FormatPrice(item.ClosePrice);
    }

    /// <summary>The price below a small tile: whole dollars from 1,000, so that it fits.</summary>
    public string TilePriceOf(HigherOrLowerItemReadModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return displayFormatter.FormatCompactPrice(item.ClosePrice >= 1000m ? decimal.Round(item.ClosePrice) : item.ClosePrice);
    }

    /// <summary>The words under the score: what they say follows from the score alone, or from the result of the friend.</summary>
    public string Verdict
    {
        get
        {
            var correctCount = Progress!.CorrectCount;
            if (FriendResult is { } friend)
            {
                var friendCount = friend.Count(outcome => outcome);
                return text[correctCount == friendCount ? "FriendTied" : correctCount > friendCount ? "FriendBeaten" : "FriendAhead", friendCount].Value;
            }

            var share = (decimal)correctCount / Progress.QuestionCount;
            return text[share switch { 1m => "VerdictPerfect", >= 0.8m => "VerdictGood", >= 0.5m => "VerdictFair", _ => "VerdictPoor" }].Value;
        }
    }

    private async Task<DailyRound?> ReadDailyRoundAsync(HigherOrLowerDrawnRound finished, CancellationToken cancellationToken)
    {
        if (FreeGameNumber is not null)
        {
            return null;
        }

        var newest = await roundReader.ReadAsync(GameSlug, null, null, cancellationToken);
        var day = newest?.PriceDate == finished.PriceDate ? tomorrowPrices.Today : finished.PriceDate.AddDays(1);
        return await tomorrowPrices.GetRoundAsync(DailyGameKey, day, GameSlug, [.. finished.Items.Select(item => item.VariantIdentifier)], cancellationToken);
    }

    private int[] ChooseHues(IReadOnlyList<HigherOrLowerItemReadModel> items)
    {
        var hues = new int[items.Count];
        for (var position = 0; position < items.Count; position++)
        {
            // A picture without a colour of its own gets one that stays the same for the item, never grey.
            var hue = pictureColour.GetHueStep(items[position].ImageSourceUrl) ?? items[position].VariantIdentifier % ItemTintColour.HueCount;
            if (position > 0)
            {
                var distance = (hue - hues[position - 1] + ItemTintColour.HueCount) % ItemTintColour.HueCount;
                hue += distance switch
                {
                    0 or 1 => SmallestHueDistance - distance,
                    ItemTintColour.HueCount - 1 => 1 - SmallestHueDistance,
                    _ => 0,
                };
            }

            hues[position] = (hue + ItemTintColour.HueCount) % ItemTintColour.HueCount;
        }

        return hues;
    }

    private bool TryReadRound(out DateOnly priceDate, out int? freeGameNumber)
    {
        freeGameNumber = null;
        var query = Request.Query;
        if (!DateOnly.TryParseExact(query[RoundParameter].ToString(), RoundFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out priceDate))
        {
            return false;
        }

        if (!query.TryGetValue(GameParameter, out var gameValue))
        {
            return true;
        }

        if (!int.TryParse(gameValue.ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number < 1)
        {
            return false;
        }

        freeGameNumber = number;
        return true;
    }

    private void SetPriceDate(HigherOrLowerDrawnRound round)
    {
        Round = round.PriceDate.ToString(RoundFormat, CultureInfo.InvariantCulture);
        PriceDateText = displayFormatter.FormatDate(new DateTimeOffset(round.PriceDate.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
        var nextGameNumber = Random.Shared.Next(1, int.MaxValue).ToString(CultureInfo.InvariantCulture);
        FreeGamePath = $"{PagePath}?{RoundParameter}={Round}&{GameParameter}={nextGameNumber}";
    }

    private string CreateShareText(HigherOrLowerProgress progress, string gameName)
    {
        var symbols = new StringBuilder();
        foreach (var outcome in progress.Outcomes)
        {
            symbols.Append(outcome ? RightSymbol : WrongSymbol);
        }

        return string.Join(
            '\n',
            text.ForGame("ResultFirstLine", GameSlug, gameName, PriceDateText, progress.CorrectCount, progress.QuestionCount),
            symbols.ToString());
    }

    private void FillMetadata(bool isStart, string shortName, string gameName)
    {
        this.SetPageType(PageType);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text.ForGame("PageTitle", GameSlug, shortName));
        Metadata.Description = text.ForGame("PageDescription", GameSlug, gameName);
        Metadata.CanonicalPath = PagePath;
        Metadata.IndexState = isStart && Progress is not null ? IndexState.Indexable : IndexState.NoIndex;
        if (FriendResult is { } friend && shareCardLinks.ForHigherOrLower(GameSlug, HigherOrLowerResult.Write(friend)) is { } cardPath)
        {
            Metadata.OpenGraph.ImagePath = cardPath;
            Metadata.OpenGraph.ImageAlternativeText = text["FriendCardText", friend.Count(outcome => outcome), friend.Count].Value;
        }

        var isDefault = PagePath == HigherOrLowerPaths.Default;
        Metadata.Breadcrumb =
        [
            new BreadcrumbEntry(text["BreadcrumbHome"].Value, "/"),
            new BreadcrumbEntry(text["BreadcrumbGame"].Value, isDefault ? null : HigherOrLowerPaths.Default),
        ];
        if (!isDefault)
        {
            Metadata.Breadcrumb = [.. Metadata.Breadcrumb, new BreadcrumbEntry(gameName, null)];
        }

        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
    }
}
