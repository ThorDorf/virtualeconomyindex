using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Features.Analytics;
using VirtualEconomyIndex.Web.Pages.Play.HigherOrLower;
using VirtualEconomyIndex.Web.Seo.Routing;
using VirtualEconomyIndex.Web.Seo.Sitemaps.StaticPages;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;
using VirtualEconomyIndex.Web.Tests.Seo.Routing;

namespace VirtualEconomyIndex.Web.Tests.Pages.Play.HigherOrLower;

/// <summary>The page in the real host with fixed items instead of the database.</summary>
public sealed partial class HigherOrLowerPageTests : IDisposable
{
    private const string PagePath = "/play/higher-or-lower/";
    private const string IndexableRobots = "index, follow, max-image-preview:large";

    private readonly HostingWebApplicationFactory baseFactory = new();
    private readonly WebApplicationFactory<Program> factory;
    private readonly FakeItemsQuery query = new();
    private readonly FakeGameListQuery games = new() { Slugs = { "cs2" } };
    private readonly FakeTimeProvider timeProvider = new(new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero));

    public HigherOrLowerPageTests()
    {
        factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddScoped<IHigherOrLowerItemsQuery>(_ => query);
            services.AddScoped<IGameListQuery>(_ => games);
            services.AddScoped<IGameShowpieceQuery, NoShowpieces>();
            services.AddSingleton<IGameSlugCache>(new ListedGames(games));
            services.AddSingleton<TimeProvider>(timeProvider);
        }));
    }

    public void Dispose()
    {
        factory.Dispose();
        baseFactory.Dispose();
    }

    [Fact]
    public async Task The_bare_page_is_indexable_and_starts_the_daily_round()
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(new Uri(PagePath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, PagePath, IndexableRobots, "public");
        Assert.Equal(new DateOnly(2026, 12, 21), query.LastRequest!.NewestPriceDate);
        Assert.Equal(new DateOnly(2026, 12, 8), query.LastRequest.OldestPriceDate);
        Assert.Contains("Question 1 of 10", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("cs2")]
    [InlineData("osrs")]
    [InlineData("poe2")]
    public async Task A_game_in_the_query_string_does_not_change_the_page(string gameSlug)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(new Uri($"{PagePath}?gameSlug={gameSlug}", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("cs2", query.LastRequest!.GameSlug);
    }

    [Fact]
    public async Task Before_the_configured_hour_the_prices_of_the_day_before_yesterday_are_used()
    {
        timeProvider.SetUtcNow(new DateTimeOffset(2026, 12, 23, 2, 59, 0, TimeSpan.Zero));
        using var client = CreateClient();
        using var response = await client.GetAsync(new Uri(PagePath, UriKind.Relative));

        Assert.Equal(new DateOnly(2026, 12, 21), query.LastRequest!.NewestPriceDate);
    }

    [Fact]
    public async Task The_whole_daily_round_is_played_with_the_form_and_no_page_holds_the_price_or_the_link_of_the_hidden_item()
    {
        using var client = CreateClient();
        var (document, html) = await GetAsync(client, PagePath);
        for (var question = 1; question <= 10; question++)
        {
            var hiddenItem = query.Items.Single(item => item.ItemName == NameOf(document, "hidden"));
            var amounts = AmountPattern().Matches(document.QuerySelector("main")!.OuterHtml).Select(match => decimal.Parse(match.Value, CultureInfo.InvariantCulture)).ToList();
            Assert.NotEmpty(amounts);
            Assert.DoesNotContain(hiddenItem.ClosePrice, amounts);
            Assert.DoesNotContain(hiddenItem.ItemPagePath!, html, StringComparison.Ordinal);

            (document, html) = await GetAsync(client, SubmitAddress(document, question % 2));
            Assert.Equal("noindex, follow", document.QuerySelector("meta[name='robots']")!.GetAttribute("content"));
        }

        Assert.All(document.QuerySelectorAll("#play .item-grid a[href^='/cs2/items/']"), link => Assert.Contains(query.Items, item => item.ItemPagePath == link.GetAttribute("href")));

        Assert.Null(document.QuerySelector("[data-card='hidden']"));
        var correctCount = document.QuerySelector("[data-result]")!.GetAttribute("data-result");
        var result = ResultTextOf(html);
        Assert.StartsWith($"Higher or lower, prices of 21 Dec 2026: {correctCount} of 10\n", result, StringComparison.Ordinal);
        var link = result[(result.LastIndexOf('\n') + 1)..];
        Assert.Matches($@"{PagePath}\?utm_source=shared-result&round=2026-12-21&friend=[01]{{10}}$", link);
        Assert.Equal(correctCount, link[^10..].Count(digit => digit == '1').ToString(CultureInfo.InvariantCulture));
        Assert.EndsWith(SubmitAddress(document, null), link, StringComparison.Ordinal);
        Assert.DoesNotContain("Item ", result, StringComparison.Ordinal);
        Assert.Equal(10, document.QuerySelectorAll(".answer-track__step--right, .answer-track__step--wrong").Length);
        Assert.Equal(11, document.QuerySelectorAll("#play .item-grid > li").Length);
        Assert.Equal("Share", document.QuerySelector("[data-result] .item-stage__button[data-enhance='copy-link'][hidden]")!.TextContent);
        Assert.Equal(["Play the round of 20 Dec 2026", "Play a free game"], document.QuerySelectorAll("[data-result] .item-stage__more").Select(link => link.TextContent));
    }

    [Fact]
    public async Task After_an_answer_the_price_moves_on_from_the_last_one_and_the_answers_stand_in_a_row()
    {
        using var client = CreateClient();
        var (start, startHtml) = await GetAsync(client, $"{PagePath}?round=2026-12-21");
        Assert.DoesNotContain("data-count-from", startHtml, StringComparison.Ordinal);
        Assert.Contains("/scripts/price-duel.js", startHtml, StringComparison.Ordinal);
        Assert.Equal(10, start.QuerySelectorAll(".answer-track__step").Length);

        var (document, html) = await GetAsync(client, $"{PagePath}?round=2026-12-21&answers=h");

        var card = document.QuerySelector("[data-card='known'][data-enhance='count-up']")!;
        Assert.Equal(PriceOf(start, "known"), decimal.Parse(card.GetAttribute("data-count-from")!, CultureInfo.InvariantCulture));
        Assert.Equal(PriceOf(document, "known"), decimal.Parse(card.GetAttribute("data-count-to")!, CultureInfo.InvariantCulture));
        Assert.Contains("/scripts/count-up.js", html, StringComparison.Ordinal);
        Assert.Single(document.QuerySelectorAll(".answer-track__step--right, .answer-track__step--wrong"));
        var isRight = PriceOf(document, "known") > PriceOf(start, "known");
        Assert.Equal(isRight ? "1" : "0", document.QuerySelector("[data-streak]")!.GetAttribute("data-streak"));
        Assert.NotNull(document.QuerySelector(isRight ? ".price-duel--moved .price-duel__reaction--right" : ".price-duel--moved .price-duel__reaction--wrong"));
    }

    [Fact]
    public async Task The_link_of_a_friend_starts_the_same_round_names_the_result_and_compares_at_the_end()
    {
        using var client = CreateClient();
        var (document, html) = await GetAsync(client, $"{PagePath}?utm_source=shared-result&round=2026-12-20&friend=1110111100");

        Assert.Contains("Your friend got 7 of 10.", html, StringComparison.Ordinal);
        Assert.Equal(new DateOnly(2026, 12, 20), query.Requests[0].NewestPriceDate);
        Assert.EndsWith("/images/share-cards/cs2/higher-or-lower/1110111100.png", document.QuerySelector("meta[property='og:image']")!.GetAttribute("content"), StringComparison.Ordinal);

        for (var question = 1; question <= 10; question++)
        {
            var isHigher = PriceOf(document, "hidden") > PriceOf(document, "known");
            (document, html) = await GetAsync(client, SubmitAddress(document, isHigher ? 0 : 1));
        }

        Assert.Equal("10", document.QuerySelector("[data-result]")!.GetAttribute("data-result"));
        Assert.Contains("You beat your friend, who got 7", document.QuerySelector("[data-result]")!.TextContent, StringComparison.Ordinal);
        Assert.EndsWith("friend=1111111111", ResultTextOf(html), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("111")]
    [InlineData("11101111002")]
    [InlineData("111011110x")]
    public async Task A_result_that_is_none_is_left_out(string friend)
    {
        using var client = CreateClient();
        var (document, html) = await GetAsync(client, $"{PagePath}?round=2026-12-21&friend={friend}");

        Assert.DoesNotContain("Your friend", html, StringComparison.Ordinal);
        Assert.DoesNotContain("share-cards", document.QuerySelector("meta[property='og:image']")!.GetAttribute("content"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_oldest_daily_round_leads_on_to_the_newest_round_and_a_free_game()
    {
        using var client = CreateClient();
        var (document, _) = await GetAsync(client, $"{PagePath}?round=2026-12-08&answers=hhhhhhhhhh");

        Assert.DoesNotContain(document.QuerySelectorAll("[data-result] a"), link => link.TextContent.StartsWith("Play the round of", StringComparison.Ordinal));
        Assert.Contains(document.QuerySelectorAll("[data-result] .item-stage__more"), link => link.GetAttribute("href") == $"{PagePath}#play");
    }

    [Fact]
    public async Task A_free_game_ends_at_the_first_mistake_and_offers_another()
    {
        using var client = CreateClient();
        var address = $"{PagePath}?round=2026-12-21&game=7";
        var (document, _) = await GetAsync(client, address);
        var known = PriceOf(document, "known");
        var hidden = PriceOf(document, "hidden");

        (document, _) = await GetAsync(client, $"{address}&answers={(hidden > known ? "l" : "h")}");

        Assert.Equal("0", document.QuerySelector("[data-result]")!.GetAttribute("data-result"));
        Assert.Null(document.QuerySelector("[data-enhance='copy-link']"));
        Assert.Contains(document.QuerySelectorAll("#play a"), link => link.GetAttribute("href")!.StartsWith($"{PagePath}?round=2026-12-21&game=", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_first_answer_counts_a_started_game_and_every_answer_a_question()
    {
        using var client = CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("Sec-Fetch-Mode", "navigate");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Sec-Fetch-Dest", "document");
        foreach (var queryString in new[] { "", "?round=2026-12-21", "?round=2026-12-21&answers=h", "?round=2026-12-21&answers=hh" })
        {
            await GetAsync(client, PagePath + queryString);
        }

        var store = factory.Services.GetRequiredService<PageViewCounterStore>();
        Assert.Equal(1, store.Peek(new DateOnly(2026, 12, 22), VisitCounterKeys.GamesStarted));
        Assert.Equal(2, store.Peek(new DateOnly(2026, 12, 22), VisitCounterKeys.QuestionsAnswered));
    }

    [Fact]
    public async Task A_question_shown_by_the_script_counts_the_answer_before_it()
    {
        using var client = CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("Sec-Fetch-Mode", "cors");
        client.DefaultRequestHeaders.TryAddWithoutValidation("Sec-Fetch-Site", "same-origin");
        client.DefaultRequestHeaders.TryAddWithoutValidation(VisitEstimator.ShownByScriptHeader, "1");
        foreach (var answers in new[] { "h", "hh", "hhh" })
        {
            await GetAsync(client, $"{PagePath}?round=2026-12-21&answers={answers}");
        }

        client.DefaultRequestHeaders.Remove(VisitEstimator.ShownByScriptHeader);
        await GetAsync(client, $"{PagePath}?round=2026-12-21&answers=hhl");

        var store = factory.Services.GetRequiredService<PageViewCounterStore>();
        Assert.Equal(1, store.Peek(new DateOnly(2026, 12, 22), VisitCounterKeys.GamesStarted));
        Assert.Equal(2, store.Peek(new DateOnly(2026, 12, 22), VisitCounterKeys.QuestionsAnswered));
        Assert.Equal(0, store.Peek(new DateOnly(2026, 12, 22), VisitCounterKeys.Pages));
    }

    [Theory]
    [InlineData("?answers=h")]
    [InlineData("?game=7")]
    [InlineData("?round=yesterday")]
    [InlineData("?round=2026-12-21&answers=x")]
    [InlineData("?round=2026-12-21&answers=hhhhhhhhhhh")]
    [InlineData("?round=2026-12-21&answers=h&answers=h")]
    [InlineData("?round=2026-12-21&game=0")]
    [InlineData("?round=2026-12-21&game=99999999999")]
    public async Task An_address_that_is_no_position_in_a_round_is_not_found(string queryString)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(new Uri(PagePath + queryString, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("2026-12-20", "2026-12-21", true)]
    [InlineData("2026-12-21", "2026-12-21", false)]
    [InlineData("2026-12-20", "2026-12-20", false)]
    public async Task Only_a_finished_older_daily_round_leads_on_to_the_newest_one(string round, string newestWithPrices, bool isExpected)
    {
        query.PriceDate = DateOnly.Parse(newestWithPrices, CultureInfo.InvariantCulture);
        using var client = CreateClient();
        var (document, _) = await GetAsync(client, $"{PagePath}?round={round}&answers=hhhhhhhhhh");

        Assert.Equal(isExpected, document.QuerySelectorAll("#play a").Any(link => link.GetAttribute("href") == PagePath + "#play"));
    }

    [Theory]
    [InlineData("2026-12-01")]
    [InlineData("2026-12-22")]
    public async Task A_round_outside_the_allowed_days_leads_to_the_newest_round(string round)
    {
        using var client = CreateClient();
        using var response = await client.GetAsync(new Uri($"{PagePath}?round={round}&answers=h", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(PagePath, response.Headers.Location!.OriginalString);
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task Without_enough_items_the_page_says_so_and_is_not_indexable_or_in_the_sitemap()
    {
        query.ItemCount = 5;
        using var client = CreateClient();
        var (document, _) = await GetAsync(client, PagePath);

        Assert.Equal("noindex, follow", document.QuerySelector("meta[name='robots']")!.GetAttribute("content"));
        Assert.Null(document.QuerySelector("main form"));
        Assert.Empty(await SitemapPathsAsync());
    }

    [Fact]
    public async Task Without_a_finished_day_the_first_round_uses_the_prices_of_today()
    {
        query.ItemCount = 5;
        query.FirstHourItemCount = 60;
        using var client = CreateClient();
        var (start, html) = await GetAsync(client, PagePath);
        var (next, _) = await GetAsync(client, SubmitAddress(start, 0));

        Assert.Contains("Question 1 of 10", html, StringComparison.Ordinal);
        Assert.DoesNotContain("losing reference price", html, StringComparison.Ordinal);
        Assert.Equal("2026-12-22", start.QuerySelector("input[name='round']")!.GetAttribute("value"));
        Assert.Equal("2026-12-22", next.QuerySelector("input[name='round']")!.GetAttribute("value"));
        Assert.Equal(new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc), query.LastBeforeHourUtc);
        Assert.Equal([PagePath], await SitemapPathsAsync());
    }

    [Fact]
    public async Task The_page_is_in_the_sitemap_the_bar_and_the_footer()
    {
        Assert.Equal([PagePath], await SitemapPathsAsync());

        var entries = await new HigherOrLowerNavigationEntryProvider().GetEntriesAsync(CancellationToken.None);
        Assert.Equal(
            [(NavigationArea.Header, PagePath, null), (NavigationArea.Footer, PagePath, "/indexes/")],
            entries.Select(entry => (entry.Area, entry.Path, entry.ParentPath)));
    }

    [Fact]
    public async Task Another_released_game_has_its_own_address_with_its_own_items_and_the_two_link_to_each_other()
    {
        const string RuneScapePath = "/play/higher-or-lower-osrs/";
        games.Slugs.Add("osrs");
        using var client = CreateClient();
        var (start, html) = await GetAsync(client, RuneScapePath);

        Assert.Equal("osrs", query.Requests[0].GameSlug);
        Assert.Equal(["RuneScapeWiki", "GrandExchangeDailyVolume"], query.Requests[0].Trades!.SourceNames);
        Assert.EndsWith(RuneScapePath, start.QuerySelector("link[rel='canonical']")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Null(start.QuerySelector("#play [data-card] img"));
        Assert.Contains("Question 1 of 10", html, StringComparison.Ordinal);
        Assert.Equal([PagePath, RuneScapePath], start.QuerySelectorAll(".price-duel-top .choice-control a").Select(link => link.GetAttribute("href")));
        Assert.Equal(RuneScapePath, start.QuerySelector(".price-duel-top [aria-current='true']")!.GetAttribute("href"));
        Assert.StartsWith(RuneScapePath + "?round=2026-12-21", SubmitAddress(start, 0), StringComparison.Ordinal);

        var (finished, finishedHtml) = await GetAsync(client, $"{RuneScapePath}?round=2026-12-21&answers=hhhhhhhhhh");
        Assert.Contains(RuneScapePath + "?utm_source=shared-result", ResultTextOf(finishedHtml), StringComparison.Ordinal);
        Assert.Contains(finished.QuerySelectorAll("main a"), link => link.GetAttribute("href") == PagePath);
        var (finishedDefault, _) = await GetAsync(client, $"{PagePath}?round=2026-12-21&answers=hhhhhhhhhh");
        Assert.Contains(finishedDefault.QuerySelectorAll("main a"), link => link.GetAttribute("href") == RuneScapePath);
        Assert.Equal([PagePath, RuneScapePath], await SitemapPathsAsync());
    }

    [Theory]
    [InlineData("/play/higher-or-lower-cs2/", HttpStatusCode.MovedPermanently)]
    [InlineData("/play/higher-or-lower-osrs/", HttpStatusCode.NotFound)]
    [InlineData("/play/higher-or-lower-mtg/", HttpStatusCode.NotFound)]
    public async Task The_default_game_has_one_address_and_a_game_that_is_not_released_or_configured_has_none(string path, HttpStatusCode expected)
    {
        // Magic: The Gathering is released here but has no settings; Old School RuneScape has settings but is not released here.
        games.Slugs.Add("mtg");
        using var client = CreateClient();
        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(expected == HttpStatusCode.MovedPermanently ? PagePath : null, response.Headers.Location?.OriginalString);
    }

    [GeneratedRegex(@"\d+\.\d+")]
    private static partial Regex AmountPattern();

    private HttpClient CreateClient() => factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    private static async Task<(IDocument Document, string Html)> GetAsync(HttpClient client, string address)
    {
        using var response = await client.GetAsync(new Uri(address, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        return (new HtmlParser().ParseDocument(html), html);
    }

    /// <summary>The address a browser requests when the button at <paramref name="buttonPosition"/> is pressed, or the one of the hidden fields alone when it is null.</summary>
    private static string SubmitAddress(IDocument document, int? buttonPosition)
    {
        var form = document.QuerySelector("#play form")!;
        var fields = form.QuerySelectorAll("input[type='hidden']")
            .Concat(buttonPosition is { } position ? [form.QuerySelectorAll("button")[position]] : [])
            .Select(field => $"{field.GetAttribute("name")}={field.GetAttribute("value")}");
        return form.GetAttribute("action")!.Split('#')[0] + "?" + string.Join('&', fields);
    }

    /// <summary>The result to copy, which only a page without scripts shows.</summary>
    private static string ResultTextOf(string html) =>
        new HtmlParser().ParseDocument(html).QuerySelector("textarea[readonly]")!.TextContent;

    /// <summary>The heading of the card.</summary>
    private static string NameOf(IDocument document, string card) => document.QuerySelector($"[data-card='{card}'] h2")!.TextContent.Trim();

    private decimal PriceOf(IDocument document, string card)
    {
        var name = NameOf(document, card);
        return query.Items.Single(item => item.ItemName == name).ClosePrice;
    }

    private async Task<List<string>> SitemapPathsAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var source = scope.ServiceProvider.GetServices<IStaticSitemapPathSource>().OfType<HigherOrLowerSitemapPathSource>().Single();
        var paths = new List<string>();
        await foreach (var url in source.GetUrlsAsync(CancellationToken.None))
        {
            paths.Add(url.Path);
        }

        return paths;
    }

    private sealed class ListedGames(FakeGameListQuery games) : IGameSlugCache
    {
        public bool Contains(string slug) => games.Slugs.Contains(slug);
    }

    private sealed class NoShowpieces : IGameShowpieceQuery
    {
        public Task<IReadOnlyList<GameShowpieceReadModel>> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<GameShowpieceReadModel>>([]);
    }

    private sealed class FakeItemsQuery : IHigherOrLowerItemsQuery
    {
        /// <summary>The newest day with prices; a request for one day gets that day.</summary>
        public DateOnly PriceDate { get; set; } = new(2026, 12, 21);

        public int ItemCount { get; set; } = 60;

        public IReadOnlyList<HigherOrLowerItemReadModel> Items => HigherOrLowerTestItems.Many(ItemCount);

        public int FirstHourItemCount { get; set; }

        public List<HigherOrLowerItemsRequest> Requests { get; } = [];

        public HigherOrLowerItemsRequest? LastRequest => Requests.Count == 0 ? null : Requests[^1];

        public DateTime? LastBeforeHourUtc { get; private set; }

        public Task<HigherOrLowerItemsReadModel?> GetOfFirstHourAsync(
            HigherOrLowerItemsRequest request,
            DateTime beforeHourUtc,
            int minimumItemCount,
            CancellationToken cancellationToken)
        {
            LastBeforeHourUtc = beforeHourUtc;
            return Task.FromResult(FirstHourItemCount == 0 ? null : HigherOrLowerTestItems.ReadModel(request.NewestPriceDate, FirstHourItemCount));
        }

        public Task<HigherOrLowerItemsReadModel?> GetAsync(HigherOrLowerItemsRequest request, CancellationToken cancellationToken)
        {
            Requests.Add(request);
            var priceDate = request.OldestPriceDate == request.NewestPriceDate ? request.NewestPriceDate : PriceDate;
            var read = HigherOrLowerTestItems.ReadModel(priceDate, ItemCount);
            return Task.FromResult<HigherOrLowerItemsReadModel?>(request.RequiresPicture
                ? read
                : read with { Items = [.. read.Items.Select(item => item with { ImageSourceUrl = null })] });
        }
    }
}
