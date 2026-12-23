using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Seo.Routing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.WhatIfPurchase;

/// <summary>
/// The page of task TLS-021 with fake queries. Today is 22 December 2026. Variant 1 rises from $20 to $30 and variant 2 falls
/// from $40 to $30, both from 22 November, with no price on 1 December; variant 3 has no history and variant 4 no current price.
/// The days before 1 December are reconstructed, except for the example items (variants 11 and 12).
/// </summary>
public sealed class WhatIfPurchasePageTests : IDisposable
{
    /// <summary>The variant whose last day is one odd listing.</summary>
    private const int OddListing = 5;

    private const string PagePath = "/cs2/tools/what-if-you-had-bought/";
    private const string Redline = "ak-47-redline";
    private const string WithoutHistory = "sport-gloves-hedge-maze";
    private static readonly DateOnly Today = new(2026, 12, 22);

    private readonly HostingWebApplicationFactory hostingFactory = new();
    private readonly List<IDisposable> disposables = [];

    public void Dispose()
    {
        disposables.ForEach(disposable => disposable.Dispose());
        hostingFactory.Dispose();
    }

    [Fact]
    public async Task The_bare_page_is_indexable_and_opens_with_a_well_known_item()
    {
        var document = await GetAsync(string.Empty, "index, follow, max-image-preview:large");

        // Every item has a month of history, so the first known one of the configured items is shown, not the strongest move.
        Assert.StartsWith("$100.00 spent on 22 Nov 2026 is now", document.AnswerText(), StringComparison.Ordinal);
        Assert.Contains("AK-47 | Redline", document.QuerySelector(".tool-picture")!.TextContent, StringComparison.Ordinal);
        Assert.Equal(
            ["?item=riser.standard&date=2026-11-22&amount=100.00", "?item=faller.standard&date=2026-11-22&amount=100.00"],
            document.QuerySelectorAll(".item-card a").Select(link => link.GetAttribute("href")!));
        var day = document.QuerySelector("#date")!;
        Assert.Equal(("2026-11-22", "2026-11-22", "2026-12-21"), (day.GetAttribute("value"), day.GetAttribute("min"), day.GetAttribute("max")));
    }

    [Theory]
    [InlineData("ak-47-redline.factory-new", "$150.00", "+50.0%", "tool__value--gain")]
    [InlineData("ak-47-redline.field-tested", "$75.00", "−25.0%", "tool__value--loss")]
    [InlineData("AK-47 | Redline", "$150.00", "+50.0%", "tool__value--gain")]
    public async Task An_answer_shows_a_gain_and_a_loss_alike_and_is_not_indexed(string item, string worth, string change, string colour)
    {
        var document = await GetAsync($"?item={Uri.EscapeDataString(item)}&date=2026-11-22&amount=100", "noindex, follow");

        Assert.Equal(worth, document.Answer());
        Assert.Equal(change, document.Facts()[0]);

        // Only the number with a sign has a colour.
        Assert.Equal(change, Assert.Single(document.QuerySelectorAll("." + colour)).TextContent);
        Assert.Contains("Before any selling fee. Prices before 2 Dec 2026 are estimates", document.AnswerText(), StringComparison.Ordinal);
        Assert.NotEmpty(document.QuerySelectorAll(".tool-graph .stage-graph__line"));
    }

    [Fact]
    public async Task An_answer_offers_other_amounts_days_and_versions()
    {
        var document = await GetAsync("?item=ak-47-redline.factory-new&date=2026-11-22&amount=250", "noindex, follow");

        var links = document.QuerySelectorAll("#tool-results a").Select(link => link.GetAttribute("href")).ToArray();
        Assert.Contains("?item=ak-47-redline.factory-new&date=2026-11-22&amount=1000.00", links);
        Assert.Contains("?item=ak-47-redline.field-tested&date=2026-11-22&amount=250.00", links);
        Assert.Equal(["$250", "1 month ago", "Factory New"], document.QuerySelectorAll("#tool-results [aria-current=true]").Select(choice => choice.TextContent));

        // A version without a current price is not offered.
        Assert.DoesNotContain("Well-Worn", document.QuerySelector("#tool-results")!.TextContent, StringComparison.Ordinal);
        Assert.NotNull(document.QuerySelector(".tool-picture a[href='/cs2/items/ak-47-redline/']"));
    }

    [Fact]
    public async Task A_hidden_item_page_is_not_linked()
    {
        var document = await GetAsync("?item=ak-47-redline.factory-new&date=2026-11-22&amount=250", "noindex, follow", itemState: IndexState.Hidden);

        Assert.Empty(document.QuerySelectorAll("a[href='/cs2/items/ak-47-redline/']"));
    }

    [Theory]
    [InlineData("2026-12-01", "2026-12-02")]
    [InlineData("2020-01-01", "2026-11-22")]
    [InlineData("2027-01-01", "2026-12-21")]
    [InlineData("22/11", "2026-11-22")]
    public async Task A_day_without_a_price_becomes_the_nearest_one(string asked, string shown)
    {
        var document = await GetAsync($"?item=ak-47-redline&date={asked}&amount=1", "noindex, follow");

        Assert.Equal(shown, document.QuerySelector("#date")!.GetAttribute("value"));
    }

    [Theory]
    [InlineData("nothing", "We do not know this item")]
    [InlineData("!!!", "We do not know this item")]
    [InlineData("ak-47-redline.nothing", "We do not know this item")]
    [InlineData("ak-47-redline.battle-scarred", "no price history")]
    [InlineData("ak-47-redline.well-worn", "no price history")]
    public async Task An_item_without_an_answer_is_explained(string item, string message)
    {
        var document = await GetAsync("?item=" + Uri.EscapeDataString(item), "noindex, follow");

        Assert.Null(document.Answer());
        Assert.Contains(message, document.AnswerText(), StringComparison.Ordinal);
    }

    private async Task<IHtmlDocument> GetAsync(string query, string robots, IndexState itemState = IndexState.Indexable, string pagePath = PagePath)
    {
        var item = VariantTestSupport.MakeItem(
            VariantTestSupport.MakeVariant(1, "factory-new", "Factory New", null),
            VariantTestSupport.MakeVariant(2, "field-tested", "Field-Tested", null),
            VariantTestSupport.MakeVariant(3, "battle-scarred", "Battle-Scarred", null),
            VariantTestSupport.MakeVariant(4, "well-worn", "Well-Worn", null) with { ReferencePrice = null },
            VariantTestSupport.MakeVariant(OddListing, "minimal-wear", "Minimal Wear", null)) with
        { IndexState = itemState };
        var factory = hostingFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IGameListQuery>();
            services.AddSingleton<IGameListQuery>(new GameListQuery());
            services.RemoveAll<IGameSlugCache>();
            services.AddSingleton<IGameSlugCache, TwoGames>();
            services.RemoveAll<IItemPageQuery>();
            services.AddSingleton<IItemPageQuery>(new ItemPageQuery(item));
            services.RemoveAll<IItemListQuery>();
            services.AddSingleton<IItemListQuery>(new ItemsWithHistory());
            services.RemoveAll<IPurchaseHistoryQuery>();
            services.AddSingleton<IPurchaseHistoryQuery>(new PurchaseHistoryQuery());
            services.RemoveAll<IMoversQuery>();
            services.AddSingleton<IMoversQuery>(new MoversQuery());
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 22, 14, 0, 0, TimeSpan.Zero)));
        }));
        disposables.Add(factory);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

        using var response = await client.GetAsync(pagePath + query);
        var html = await response.Content.ReadAsStringAsync();
        PublicPageAssertions.AssertPublicPage(response, html, pagePath, robots, "public, max-age=60, s-maxage=300");
        return new HtmlParser().ParseDocument(html);
    }

    [Fact]
    public async Task Another_game_answers_in_its_own_currency()
    {
        var document = await GetAsync("?item=ak-47-redline.factory-new&date=2026-11-22", "noindex, follow", pagePath: "/osrs/tools/what-if-you-had-bought/");

        Assert.StartsWith("1,000,000 gp spent on 22 Nov 2026 is now 1,500,000 gp", document.AnswerText(), StringComparison.Ordinal);
        Assert.DoesNotContain("$", document.QuerySelector(".tool")!.TextContent, StringComparison.Ordinal);
        Assert.Equal("What If You Had Bought It? OSRS Item Calculator", document.Title);
    }

    [Fact]
    public async Task One_odd_price_on_the_last_day_is_not_the_worth_of_today()
    {
        var document = await GetAsync("?item=ak-47-redline.minimal-wear&amount=100", "noindex, follow");

        Assert.Equal("$100.00", document.Answer());
    }

    [Fact]
    public async Task The_strip_offers_only_items_with_a_history()
    {
        var document = await GetAsync(string.Empty, "index, follow, max-image-preview:large");

        var offered = document.QuerySelectorAll("#tool-strip-row a").Select(link => link.GetAttribute("href")).ToList();
        Assert.Equal("?item=" + Redline, Assert.Single(offered));
    }

    private sealed class ItemsWithHistory : IItemListQuery
    {
        public Task<ItemListReadModel?> GetAsync(string gameSlug, string? categoryPath, ItemListFilter filter, ItemListSort sort, PagedRequest page, CancellationToken cancellationToken) =>
            new FixedItemListQuery(filter.PricedBetween == (Today.AddDays(-365), Today.AddDays(-2)) ? [Listed(Redline)] : [Listed(WithoutHistory)])
                .GetAsync(gameSlug, categoryPath, filter, sort, page, cancellationToken);
    }

    private static ItemListItemReadModel Listed(string slug) =>
        new(slug, slug, null, null, null, null, VariantTestSupport.Price(30m, null), null, null, null, 1, 1, 30m, []);

    private sealed class TwoGames : IGameSlugCache
    {
        public bool Contains(string slug) => slug is "cs2" or "osrs";

        public string? GetCurrencyCode(string slug) => slug == "osrs" ? "OSRSCOINS" : null;
    }

    private sealed class GameListQuery : IGameListQuery
    {
        public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new GameListReadModel(
            [
                new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 10),
                new GameListEntryReadModel(2, "osrs", "Old School RuneScape", "OSRS", 10, "OSRSCOINS"),
            ]));
    }

    private sealed class ItemPageQuery(ItemPageReadModel item) : IItemPageQuery
    {
        public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken) =>
            Task.FromResult(itemSlug == Redline ? item : null);
    }

    private sealed class PurchaseHistoryQuery : IPurchaseHistoryQuery
    {
        public Task<IReadOnlySet<string>> GetItemsWithHistoryAsync(short gameIdentifier, IReadOnlyCollection<string> itemSlugs, DateOnly fromDate, DateOnly untilDate, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<string>>(itemSlugs.Where(slug => slug != WithoutHistory).ToHashSet());

        public Task<IReadOnlyList<PurchaseHistoryDayReadModel>> GetAsync(short gameIdentifier, int variantIdentifier, DateOnly fromDate, CancellationToken cancellationToken)
        {
            var firstPrice = variantIdentifier switch { 1 or 11 or OddListing => 20m, 2 or 12 => 40m, _ => 0m };
            IReadOnlyList<PurchaseHistoryDayReadModel> days = firstPrice == 0m
                ? []
                : Enumerable.Range(0, 31)
                    .Select(offset => Today.AddDays(offset - 30))
                    .Where(date => date != new DateOnly(2026, 12, 1))
                    .Select(date => new PurchaseHistoryDayReadModel(date, date != Today ? firstPrice : variantIdentifier == OddListing ? 900m : 30m, variantIdentifier < 10 && date < new DateOnly(2026, 12, 1)))
                    .ToList();
            return Task.FromResult(days);
        }
    }

    private sealed class MoversQuery : IMoversQuery
    {
        public Task<MoversReadModel?> GetAsync(string gameSlug, string windowKey, MoversDirection direction, CancellationToken cancellationToken)
        {
            // No example: a move the other way in the daily closes, and an item without history.
            var isGainers = direction == MoversDirection.Gainers;
            MoversRowReadModel[] rows =
            [
                Row(2, isGainers ? 12 : 11, "Wrong way"),
                Row(3, 3, "New item"),
                Row(4, isGainers ? 11 : 12, isGainers ? "Riser" : "Faller"),
            ];
            return Task.FromResult<MoversReadModel?>(new MoversReadModel(
                new MoversGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
                windowKey,
                direction,
                new DateTime(2026, 12, 22, 13, 0, 0, DateTimeKind.Utc),
                rows));
        }

        private static MoversRowReadModel Row(byte position, int variantIdentifier, string name) => new(
            position, variantIdentifier, name, name.ToLowerInvariant().Replace(' ', '-'), string.Empty, "standard", null, null, VariantTestSupport.Price(1m, null), 1m, 0m, null);
    }
}
