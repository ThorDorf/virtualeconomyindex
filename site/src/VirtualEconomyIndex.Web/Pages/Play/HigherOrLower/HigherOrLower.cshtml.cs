using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChoiceControl;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.ItemGraphTile;
using VirtualEconomyIndex.Web.Components.ItemTint;
using VirtualEconomyIndex.Web.Components.Stage;
using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Features.ShareCards;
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
    IAbsoluteUrlBuilder absoluteUrlBuilder,
    IDisplayFormatter displayFormatter,
    IItemPictureColour pictureColour,
    ShareCardLinks shareCardLinks,
    IOptions<HigherOrLowerOptions> options,
    IStringLocalizer<HigherOrLowerModel> text) : PublicPageModel
{
    /// <summary>The query parameter with the day of the prices, such as <c>2026-12-21</c>.</summary>
    public const string RoundParameter = "round";

    /// <summary>The query parameter with the number of a free game; absent in the daily round.</summary>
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

    private const string NameBar = " | ";
    private const string RoundFormat = "yyyy-MM-dd";
    private const string RightSymbol = "🟩";
    private const string WrongSymbol = "🟥";

    /// <summary>The address of the daily round for the items of this page.</summary>
    public string PagePath { get; private set; } = HigherOrLowerPaths.Default;

    /// <summary>The slug of the game whose items are compared.</summary>
    public string GameSlug { get; private set; } = string.Empty;

    /// <summary>The full name of the game whose items are compared.</summary>
    public string GameName { get; private set; } = string.Empty;

    /// <summary>The other games that can be played.</summary>
    public IReadOnlyList<HigherOrLowerPlayableGame> OtherGames { get; private set; } = [];

    /// <summary><see cref="OtherGames"/> as tiles, each with an item of its game; only filled where they are shown, before and after a round.</summary>
    public IReadOnlyList<ItemGraphTileContent> OtherGameTiles { get; private set; } = [];

    /// <summary>Every game with a round, the current one marked; empty while there is no other one.</summary>
    public IReadOnlyList<ChoiceItem> GameChoices { get; private set; } = [];

    /// <summary>Where the end of the page leads: the indexes and marketplaces are about the default game only.</summary>
    public IReadOnlyList<WhereNextPlace> NextPlaces => PagePath == HigherOrLowerPaths.Default
        ? [WhereNextPlace.Movers, WhereNextPlace.Indexes, WhereNextPlace.Marketplaces]
        : [WhereNextPlace.Movers];

    public string Heading { get; private set; } = string.Empty;

    /// <summary>Where the visitor stands, or null when there are not enough items for a round.</summary>
    public HigherOrLowerProgress? Progress { get; private set; }

    /// <summary>The day of the prices as the address carries it.</summary>
    public string Round { get; private set; } = string.Empty;

    /// <summary>The number of the free game, or null in the daily round.</summary>
    public int? FreeGameNumber { get; private set; }

    public bool IsDaily => FreeGameNumber is null;

    /// <summary>True when newer prices may be ready, so a finished daily round leads on to the newest one.</summary>
    public bool IsOlderRound { get; private set; }

    /// <summary>The day of the prices, formatted for display.</summary>
    public string PriceDateText { get; private set; } = string.Empty;

    /// <summary>Where the prices come from, for the title of each price.</summary>
    public string PriceSourceText { get; private set; } = string.Empty;

    /// <summary>Where all prices of the round come from, below the round.</summary>
    public string PriceNoteText { get; private set; } = string.Empty;

    /// <summary>The daily round of the day before, offered after a finished daily round; null when there is none.</summary>
    public string? PreviousRoundPath { get; private set; }

    /// <summary>The day of the prices of <see cref="PreviousRoundPath"/>, formatted for display.</summary>
    public string PreviousRoundDateText { get; private set; } = string.Empty;

    /// <summary>When a new daily round starts, in Coordinated Universal Time.</summary>
    public string NewRoundTimeText => new TimeOnly(options.Value.NewPricesFromHourUtc, 0).ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>The start tag of the known card. After an answer the script moves its price on from the one before; Razor prints an empty data attribute for null.</summary>
    public IHtmlContent KnownCardStart
    {
        get
        {
            var card = new TagBuilder("div") { TagRenderMode = TagRenderMode.StartTag };
            card.AddCssClass("grid");
            card.MergeAttribute("data-card", "known");
            if (Progress is { PreviousItem: { } previousItem } progress)
            {
                card.MergeAttribute("data-enhance", "count-up");
                card.MergeAttribute("data-count-from", previousItem.ClosePrice.ToString(CultureInfo.InvariantCulture));
                card.MergeAttribute("data-count-to", progress.KnownItem.ClosePrice.ToString(CultureInfo.InvariantCulture));
            }

            return card;
        }
    }

    /// <summary>The address of a new free game on the same prices.</summary>
    public string FreeGamePath { get; private set; } = string.Empty;

    /// <summary>The result of a finished daily round as plain text, without the items or their prices.</summary>
    public string ResultText { get; private set; } = string.Empty;

    /// <summary>The words sent with the link of a finished daily round.</summary>
    public string ShareText { get; private set; } = string.Empty;

    /// <summary>The finished daily round as its link carries it; empty before the end.</summary>
    public string SharedResult { get; private set; } = string.Empty;

    /// <summary>The result of the friend whose link the visitor opened, or null.</summary>
    public IReadOnlyList<bool>? FriendResult { get; private set; }

    public IStringLocalizer<HigherOrLowerModel> Text => text;

    public IReadOnlyList<BreadcrumbEntry> Trail => Metadata.Breadcrumb;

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
        GameName = game?.Name ?? GameSlug;
        var shortName = game?.ShortName ?? GameSlug;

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
            Progress = HigherOrLowerProgress.Create(round.Items, answers, endsAtFirstMistake: !IsDaily);
            IsOlderRound = round.PriceDate < roundReader.NewestPriceDate && await HasNewerRoundAsync(round.PriceDate, cancellationToken);
            SetPriceDate(round);
        }

        FriendResult = IsDaily && !isStart ? HigherOrLowerResult.TryRead(Request.Query[FriendParameter], options.Value.DailyQuestionCount) : null;

        if (Progress is null && !isStart)
        {
            return NotFound();
        }

        if (Progress is { IsFinished: true } && IsDaily)
        {
            SharedResult = HigherOrLowerResult.Write(Progress.Outcomes);
            ShareText = CreateShareText(Progress);
            ResultText = string.Join('\n', ShareText, absoluteUrlBuilder.Build($"{PagePath}?{SourceParameter}={SharedResultSource}&{RoundParameter}={Round}&{FriendParameter}={SharedResult}"));
            await SetPreviousRoundAsync(round!.PriceDate.AddDays(-1), cancellationToken);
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
                return new ItemGraphTileContent(other.Name, other.Path, picture, pictureColour.GetHueStep(picture, other.GameSlug), Caption: text["PlayDaily"].Value);
            })];
        }

        GameChoices = OtherGames.Count == 0 ? [] : [.. playableGames.Select(playable => new ChoiceItem(playable.Name, playable.Path, playable.GameSlug == GameSlug))];
        FillMetadata(isStart, shortName);
        return Page();
    }

    /// <summary>The name of an item with the variant whose price is used.</summary>
    public string NameOf(HigherOrLowerItemReadModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return VariantLabels.Shown(item.VariantLabel) is { } label ? text["ItemWithVariant", item.ItemName, label].Value : item.ItemName;
    }

    /// <summary>The half of an item whose price is known: the price needs no words.</summary>
    public StageContent CreateKnownStage(HigherOrLowerItemReadModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return CreateStage(item) with { Number = displayFormatter.FormatPrice(item.ClosePrice) };
    }

    /// <summary>The half of the item whose price is asked for: neither its price nor its page link may be in the HTML.</summary>
    public StageContent CreateHiddenStage(HigherOrLowerItemReadModel item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return CreateStage(item) with { Number = text["HiddenNumber"].Value };
    }

    /// <summary>The end of a round, in the colour of its last item.</summary>
    public StageContent CreateResultStage(HigherOrLowerProgress progress)
    {
        ArgumentNullException.ThrowIfNull(progress);
        var name = IsDaily
            ? IsOlderRound ? "ResultNameOlder" : "ResultNameDaily"
            : progress.CorrectCount == progress.QuestionCount ? "ResultNameComplete" : "ResultNameFree";
        return new StageContent(
            IsDaily ? text["ResultDaily", progress.CorrectCount, progress.QuestionCount].Value : text["ResultFree", progress.CorrectCount].Value,
            Kind: text[name, PriceDateText].Value,
            Lead: FriendResult is { } friend ? CompareWithFriend(progress.CorrectCount, friend) : null,
            ImageKey: ImageKeyOf(progress.KnownItem),
            Tint: TintOf(progress.KnownItem),
            Note: IsDaily && !IsOlderRound ? text["NextDaily", NewRoundTimeText].Value : null);
    }

    private string CompareWithFriend(int correctCount, IReadOnlyList<bool> friend)
    {
        var friendCount = friend.Count(outcome => outcome);
        var name = correctCount == friendCount ? "FriendTied" : correctCount > friendCount ? "FriendBeaten" : "FriendAhead";
        return text[name, friendCount].Value;
    }

    private StageContent CreateStage(HigherOrLowerItemReadModel item)
    {
        var name = item.ItemName;
        var bar = name.IndexOf(NameBar, StringComparison.Ordinal);
        return new StageContent(
            bar > 0 ? name[(bar + NameBar.Length)..] : name,
            Kind: bar > 0 ? name[..bar] : null,
            Note: VariantLabels.Shown(item.VariantLabel),
            ImageKey: ImageKeyOf(item),
            Tint: TintOf(item));
    }

    private static string? ImageKeyOf(HigherOrLowerItemReadModel item) => string.IsNullOrWhiteSpace(item.ImageSourceUrl) ? null : item.ImageSourceUrl;

    /// <summary>The colour of the picture. An item without a picture, or a picture without one gets a colour that stays the same for the item, never grey.</summary>
    private int TintOf(HigherOrLowerItemReadModel item) =>
        pictureColour.GetHueStep(item.ImageSourceUrl) ?? item.VariantIdentifier % ItemTintColour.HueCount;

    /// <summary>False when the closing prices of a later day are late: then this round is still the round of the day.</summary>
    private async Task<bool> HasNewerRoundAsync(DateOnly priceDate, CancellationToken cancellationToken) =>
        await roundReader.ReadAsync(GameSlug, null, null, cancellationToken) is { } newest && newest.PriceDate > priceDate;

    private async Task SetPreviousRoundAsync(DateOnly priceDate, CancellationToken cancellationToken)
    {
        if (priceDate >= roundReader.OldestPriceDate && await roundReader.ReadAsync(GameSlug, priceDate, null, cancellationToken) is not null)
        {
            PreviousRoundPath = $"{PagePath}?{RoundParameter}={priceDate.ToString(RoundFormat, CultureInfo.InvariantCulture)}";
            PreviousRoundDateText = FormatDay(priceDate);
        }
    }

    private string FormatDay(DateOnly day) => displayFormatter.FormatDate(new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));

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
        PriceDateText = FormatDay(round.PriceDate);
        PriceSourceText = text[round.HasClosingPrices ? "PriceSource" : "PriceSourceFirstRound", PriceDateText].Value;
        PriceNoteText = text[round.HasClosingPrices ? "PriceNote" : "PriceNoteFirstRound", PriceDateText].Value;
        var nextGameNumber = Random.Shared.Next(1, int.MaxValue).ToString(CultureInfo.InvariantCulture);
        FreeGamePath = $"{PagePath}?{RoundParameter}={Round}&{GameParameter}={nextGameNumber}";
    }

    private string CreateShareText(HigherOrLowerProgress progress)
    {
        var symbols = new StringBuilder();
        foreach (var outcome in progress.Outcomes)
        {
            symbols.Append(outcome ? RightSymbol : WrongSymbol);
        }

        return string.Join(
            '\n',
            text.ForGame("ResultFirstLine", GameSlug, GameName, PriceDateText, progress.CorrectCount, progress.QuestionCount),
            symbols.ToString());
    }

    private void FillMetadata(bool isStart, string shortName)
    {
        Heading = text.ForGame("Heading", GameSlug, GameName);
        this.SetPageType(PageType);
        Metadata.Title = pagePatternBuilder.FinishHandWrittenTitle(text.ForGame("PageTitle", GameSlug, shortName));
        Metadata.Description = text.ForGame("PageDescription", GameSlug, GameName);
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
            Metadata.Breadcrumb = [.. Metadata.Breadcrumb, new BreadcrumbEntry(GameName, null)];
        }

        Metadata.StructuredData.Add(webPageNodeBuilder.Build(Metadata));
    }
}
