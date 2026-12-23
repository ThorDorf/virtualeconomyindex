using System.Net;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Pages.Statistics.Topic;
using VirtualEconomyIndex.Web.Tests.Pages.Company.Press;

namespace VirtualEconomyIndex.Web.Tests.Pages.Statistics.Topic;

/// <summary>The four statistics pages with their published texts, against the sample database.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class StatisticsTopicIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    public static TheoryData<string, int, int, int> Topics => new()
    {
        { "cs2-case-prices", 6, 3, 1 },
        { "most-expensive-cs2-skins", 2, 3, 1 },
        { "cs2-marketplace-fees", 2, 3, 0 },
        { "cs2-skin-price-trends", 4, 3, 2 },
    };

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Theory]
    [MemberData(nameof(Topics))]
    public async Task A_page_shows_bars_and_items_and_has_sentences_to_quote_and_to_cite(string topic, int minimumSentences, int bars, int cardRows)
    {
        using var host = await CreateHostAsync();
        using var client = host.CreateClient();

        var page = await ReadAsync(client, $"/statistics/{topic}/");

        Assert.Single(page.QuerySelectorAll("h1"));
        var sentences = page.QuerySelector(".prose > ul")!.Children.Select(item => item.TextContent).ToList();
        Assert.True(sentences.Count >= minimumSentences, string.Join('\n', sentences));
        Assert.All(sentences, sentence => Assert.DoesNotContain("{{", sentence, StringComparison.Ordinal));
        Assert.All(sentences, sentence => Assert.DoesNotContain("—", sentence, StringComparison.Ordinal));
        Assert.Equal(bars, page.QuerySelectorAll(".share-bars__row").Length);
        var rows = page.QuerySelectorAll("section > .item-grid");
        Assert.Equal(cardRows, rows.Length);
        Assert.All(rows, row => Assert.NotEmpty(row.QuerySelectorAll("a.item-card__link")));
        Assert.Contains($"https://virtualeconomyindex.com/statistics/{topic}/", page.QuerySelector("[data-citation]")!.TextContent, StringComparison.Ordinal);
        Assert.Contains("\"Dataset\"", page.QuerySelector("script[type='application/ld+json']")!.TextContent, StringComparison.Ordinal);

        // The sample database has too few fixed fees for a lowest one, so the page of the fees gets no card.
        Assert.Equal(topic == "cs2-marketplace-fees" ? 3 : 2, page.QuerySelectorAll("a.statistics-card[href^='/statistics/']").Length);
        Assert.Null(page.QuerySelector("meta[name='robots'][content*='noindex']"));
    }

    [Fact]
    public async Task The_pages_are_in_the_sitemap_and_in_the_footer()
    {
        using var host = await CreateHostAsync();
        using var client = host.CreateClient();

        var sitemap = await client.GetStringAsync(new Uri("/sitemaps/pages-1.xml", UriKind.Relative));

        Assert.All(StatisticsTopicDescriptor.All, topic => Assert.Contains($"/statistics/{topic.Slug}/", sitemap, StringComparison.Ordinal));
        Assert.NotNull((await ReadAsync(client, "/")).QuerySelector("footer a[href='/statistics/cs2-case-prices/']"));
    }

    [Theory]
    [InlineData("/statistics/cs2-market-size/")]
    [InlineData("/statistics/nothing/")]
    public async Task An_unknown_topic_is_not_found(string path)
    {
        using var host = await CreateHostAsync();
        using var client = host.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private Task<PublishedContentHost> CreateHostAsync() => PublishedContentHost.CreateAsync(
        fixture,
        [.. StatisticsTopicDescriptor.All.Select(topic => ("Statistics", $"statistics/{topic.Slug}.md", StatisticsPaths.Topic(topic.Slug)))]);

    private static async Task<IHtmlDocument> ReadAsync(HttpClient client, string path) =>
        new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri(path, UriKind.Relative)));
}
