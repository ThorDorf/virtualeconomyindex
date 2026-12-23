using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Indexes;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Tests.Hosting;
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
    private const string PagePath = "/cs2/tools/what-if-you-had-bought/";
    private const string Redline = "ak-47-redline";
    private static readonly DateOnly Today = new(2026, 12, 22);

    private readonly HostingWebApplicationFactory hostingFactory = new();
    private readonly List<IDisposable> disposables = [];

    public void Dispose()
    {
        disposables.ForEach(disposable => disposable.Dispose());
        hostingFactory.Dispose();
    }

    [Fact]
    public async Task The_bare_page_is_indexable_and_shows_rises_and_falls_from_the_movers()
    {
        var document = await GetAsync(string.Empty, "index, follow, max-image-preview:large");

        var links = document.QuerySelectorAll(".item-card a").Select(link => link.GetAttribute("href")!).ToArray();
        Assert.Equal(
            ["?item=riser.standard&date=2026-11-22&amount=100.00", "?item=faller.standard&date=2026-11-22&amount=100.00"],
            links);
        Assert.Contains("a gain of $50.00", Results(document), StringComparison.Ordinal);
        Assert.StartsWith("What if you had bought it?", document.QuerySelector("h1")!.TextContent, StringComparison.Ordinal);
        Assert.StartsWith("For example:", document.QuerySelector(".item-stage__lead")!.TextContent, StringComparison.Ordinal);
        Assert.Equal("Riser", document.QuerySelector("#item")!.GetAttribute("value"));
        Assert.Equal("2026-11-22", document.QuerySelector("#date")!.GetAttribute("value"));
        Assert.Equal("2025-12-22", document.QuerySelector("#date")!.GetAttribute("min"));
        Assert.Equal("2026-12-21", document.QuerySelector("#date")!.GetAttribute("max"));
    }

    [Fact]
    public async Task Without_movers_the_bare_page_still_offers_the_form()
    {
        var document = await GetAsync(string.Empty, "index, follow, max-image-preview:large", hasMovers: false);

        Assert.Equal("What if you had bought it?", document.QuerySelector("h1")!.TextContent);
        Assert.Empty(document.QuerySelectorAll(".item-card, .stage-graph, [role=alert]"));
        Assert.Equal("100.00", document.QuerySelector("#amount")!.GetAttribute("value"));
    }

    [Theory]
    [InlineData("ak-47-redline.factory-new", "$150.00", "+50.0%", "a gain of $50.00")]
    [InlineData("ak-47-redline.field-tested", "$75.00", "−25.0%", "a loss of $25.00")]
    [InlineData("AK-47 | Redline", "$150.00", "+50.0%", "a gain of $50.00")]
    [InlineData("AK-47 | Redline, field-tested", "$75.00", "−25.0%", "a loss of $25.00")]
    public async Task An_answer_shows_a_gain_and_a_loss_alike_and_is_not_indexed(string item, string worth, string change, string sentence)
    {
        var document = await GetAsync($"?item={Uri.EscapeDataString(item)}&date=2026-11-22&amount=100", "noindex, follow");
        var results = Results(document);

        Assert.Equal(worth, document.QuerySelector("output .price-display__value")!.TextContent);
        Assert.Contains(change, document.QuerySelector("output .price-display__change")!.TextContent, StringComparison.Ordinal);
        Assert.Contains(sentence, document.QuerySelector("output .item-stage__lead")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("before selling fees", results, StringComparison.Ordinal);
        Assert.Contains("That is 9 of these 30 days", results, StringComparison.Ordinal);
        Assert.Contains("Prices before 2 Dec 2026 are estimates", results, StringComparison.Ordinal);
        Assert.Equal(30, document.QuerySelectorAll("output table tbody tr").Length);
        Assert.NotEmpty(document.QuerySelectorAll("output .stage-graph__line"));
        Assert.Contains("Prices before 2 Dec 2026 are estimates.", document.QuerySelector(".item-stage__lead")!.TextContent, StringComparison.Ordinal);
        Assert.StartsWith("AK-47 | Redline, ", document.QuerySelector("#item")!.GetAttribute("value"), StringComparison.Ordinal);
        Assert.Equal(2, document.QuerySelectorAll(".item-card").Length);
        Assert.StartsWith("What if you had spent $100.00 on AK-47 | Redline", document.Title, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_answer_links_to_the_item_and_to_the_other_variants()
    {
        var document = await GetAsync("?item=ak-47-redline.factory-new&date=2026-11-22&amount=250", "noindex, follow");

        var links = document.QuerySelectorAll("output a").Select(link => link.GetAttribute("href")).ToArray();
        Assert.Contains("/cs2/items/ak-47-redline/", links);
        Assert.Contains("?item=ak-47-redline.field-tested&date=2026-11-22&amount=250.00", links);
        Assert.Equal("Factory New", document.QuerySelector("output .choice-control [aria-current=true]")!.TextContent);
        // Every version but the one without a current price.
        Assert.Equal(3, document.QuerySelectorAll("output .choice-control a").Length);
    }

    [Fact]
    public async Task A_hidden_item_page_is_not_linked()
    {
        var document = await GetAsync("?item=ak-47-redline.factory-new&date=2026-11-22&amount=250", "noindex, follow", itemState: IndexState.Hidden);

        Assert.DoesNotContain("/cs2/items/ak-47-redline/", document.QuerySelectorAll("output a").Select(link => link.GetAttribute("href")));
    }

    [Theory]
    [InlineData("item=nothing&date=2026-11-22&amount=1", "item", "We do not know this item")]
    [InlineData("item=!!!&date=2026-11-22&amount=1", "item", "We do not know this item")]
    [InlineData("item=ak-47-redline.nothing&date=2026-11-22&amount=1", "item", "We do not know this item")]
    [InlineData("item=&date=2026-11-22&amount=1", "item", "Choose an item")]
    [InlineData("item=ak-47-redline.battle-scarred&date=2026-11-22&amount=1", "item", "no price history")]
    [InlineData("item=ak-47-redline.well-worn&date=2026-11-22&amount=1", "item", "current price")]
    [InlineData("item=ak-47-redline&date=&amount=1", "date", "Enter a date")]
    [InlineData("item=ak-47-redline&date=2026-11-22&amount=", "amount", "Enter an amount")]
    [InlineData("item=ak-47-redline&date=22/11&amount=1", "date", "Enter a date")]
    [InlineData("item=ak-47-redline&date=2025-12-21&amount=1", "date", "Choose 22 Dec 2025 or a later day")]
    [InlineData("item=ak-47-redline&date=2026-12-22&amount=1", "date", "before today")]
    [InlineData("item=ak-47-redline&date=2026-10-01&amount=1", "date", "start on 22 Nov 2026")]
    [InlineData("item=ak-47-redline&date=2026-12-01&amount=1", "date", "nearest days with one are 30 Nov 2026 and 2 Dec 2026")]
    [InlineData("item=ak-47-redline&date=2026-11-22&amount=0", "amount", "Enter an amount")]
    [InlineData("item=ak-47-redline&date=2026-11-22&amount=abc", "amount", "Enter an amount")]
    public async Task A_wrong_field_is_named_and_gives_no_answer(string query, string field, string message)
    {
        var document = await GetAsync("?" + query, "noindex, follow");

        Assert.Equal([field], document.QuerySelectorAll("[aria-invalid=true]").Select(input => input.Id));
        Assert.Contains(message, document.QuerySelector($"#{field}-error")!.TextContent, StringComparison.Ordinal);
        Assert.Contains(message, document.QuerySelector(".what-if__answer [role=alert]")!.TextContent, StringComparison.Ordinal);
        Assert.Empty(document.QuerySelectorAll("output .price-display"));
    }

    private static string Results(IHtmlDocument document) => string.Concat(document.QuerySelectorAll("output").Select(output => output.TextContent));

    private async Task<IHtmlDocument> GetAsync(string query, string robots, bool hasMovers = true, IndexState itemState = IndexState.Indexable)
    {
        var item = VariantTestSupport.MakeItem(
            VariantTestSupport.MakeVariant(1, "factory-new", "Factory New", null),
            VariantTestSupport.MakeVariant(2, "field-tested", "Field-Tested", null),
            VariantTestSupport.MakeVariant(3, "battle-scarred", "Battle-Scarred", null),
            VariantTestSupport.MakeVariant(4, "well-worn", "Well-Worn", null) with { ReferencePrice = null }) with
        { IndexState = itemState };
        var factory = hostingFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IGameListQuery>();
            services.AddSingleton<IGameListQuery>(new GameListQuery());
            services.RemoveAll<IItemPageQuery>();
            services.AddSingleton<IItemPageQuery>(new ItemPageQuery(item));
            services.RemoveAll<IPurchaseHistoryQuery>();
            services.AddSingleton<IPurchaseHistoryQuery>(new PurchaseHistoryQuery());
            services.RemoveAll<IMoversQuery>();
            services.AddSingleton<IMoversQuery>(new MoversQuery(hasMovers));
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(2026, 12, 22, 14, 0, 0, TimeSpan.Zero)));
        }));
        disposables.Add(factory);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });

        using var response = await client.GetAsync(PagePath + query);
        var html = await response.Content.ReadAsStringAsync();
        PublicPageAssertions.AssertPublicPage(response, html, PagePath, robots, "public, max-age=60, s-maxage=300");
        return new HtmlParser().ParseDocument(html);
    }

    private sealed class GameListQuery : IGameListQuery
    {
        public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new GameListReadModel([new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 10)]));
    }

    private sealed class ItemPageQuery(ItemPageReadModel item) : IItemPageQuery
    {
        public Task<ItemPageReadModel?> GetAsync(string gameSlug, string itemSlug, CancellationToken cancellationToken) =>
            Task.FromResult(itemSlug == Redline ? item : null);
    }

    private sealed class PurchaseHistoryQuery : IPurchaseHistoryQuery
    {
        public Task<IReadOnlyList<PurchaseHistoryDayReadModel>> GetAsync(short gameIdentifier, int variantIdentifier, DateOnly fromDate, CancellationToken cancellationToken)
        {
            var firstPrice = variantIdentifier switch { 1 or 11 => 20m, 2 or 12 => 40m, _ => 0m };
            IReadOnlyList<PurchaseHistoryDayReadModel> days = firstPrice == 0m
                ? []
                : Enumerable.Range(0, 31)
                    .Select(offset => Today.AddDays(offset - 30))
                    .Where(date => date != new DateOnly(2026, 12, 1))
                    .Select(date => new PurchaseHistoryDayReadModel(date, date == Today ? 30m : firstPrice, variantIdentifier < 10 && date < new DateOnly(2026, 12, 1)))
                    .ToList();
            return Task.FromResult(days);
        }
    }

    private sealed class MoversQuery(bool hasRows) : IMoversQuery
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
                hasRows ? new DateTime(2026, 12, 22, 13, 0, 0, DateTimeKind.Utc) : null,
                hasRows ? rows : []));
        }

        private static MoversRowReadModel Row(byte position, int variantIdentifier, string name) => new(
            position, variantIdentifier, name, name.ToLowerInvariant().Replace(' ', '-'), string.Empty, "standard", null, null, VariantTestSupport.Price(1m, null), 1m, 0m, null);
    }
}
