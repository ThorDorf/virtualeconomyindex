using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Home.Shell;
using static VirtualEconomyIndex.Web.Tests.Pages.Collections.Collection.CollectionTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Collections.Collection;

/// <summary>The collection page rendered by the real Web host with fake queries and no database.</summary>
public sealed class CollectionPageRenderingTests
{
    [Fact]
    public async Task The_page_shows_tiles_tier_tables_trade_up_paths_cases_and_the_summary()
    {
        var (status, html) = await GetAsync(StandardPage());

        Assert.True(status == HttpStatusCode.OK, html);
        var document = await new HtmlParser().ParseDocumentAsync(html);
        Assert.Equal(5, document.QuerySelectorAll("dl.statistic-grid .statistic-tile").Length);
        Assert.Equal(2, document.QuerySelectorAll("table.data-table").Length);
        Assert.Equal(
            ["/cs2/items/covert-one/", "/cs2/items/covert-unpriced/", "/cs2/items/classified-one/", "/cs2/items/classified-two/"],
            document.QuerySelectorAll("table.data-table tbody th a").Select(link => link.GetAttribute("href")));
        Assert.Equal(
            ["Items", "Trade-up paths", "Cases", "Group summary"],
            document.QuerySelectorAll("main h2").Select(heading => heading.TextContent.Trim()));
        Assert.Contains("0.00\u20130.80", html.Replace("&#x2013;", "\u2013", StringComparison.Ordinal), StringComparison.Ordinal);
        Assert.NotNull(document.QuerySelector("a[href='/cs2/cases/kilowatt-case/']"));
        Assert.NotNull(document.QuerySelector("a[href='/cs2/tools/trade-up-calculator/']"));
        Assert.Single(document.QuerySelectorAll("h1"));
    }

    [Fact]
    public async Task A_collection_whose_items_have_no_price_answers_200_with_missing_values()
    {
        var (status, html) = await GetAsync(Page(IndexState.NoIndex, Tier("Covert", Item(1, "a", null))));

        Assert.True(status == HttpStatusCode.OK, html);
        var document = await new HtmlParser().ParseDocumentAsync(html);
        var cells = document.QuerySelectorAll("table.data-table tbody tr td");
        Assert.Equal(4, cells.Length);
        Assert.Null(document.QuerySelector("table.data-table data.price-display__value"));
        Assert.Contains("No data", cells[1].TextContent, StringComparison.Ordinal);
    }

    private static async Task<(HttpStatusCode Status, string Html)> GetAsync(CollectionPageReadModel page)
    {
        using var baseFactory = new HostingWebApplicationFactory();
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IGameListQuery>();
            services.AddScoped<IGameListQuery>(_ => new FakeGameListQuery(new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 1200)));
            services.RemoveAll<ICollectionPageQuery>();
            services.AddScoped<ICollectionPageQuery>(_ => new FakeCollectionPageQuery(page));
            services.RemoveAll<ICollectionListQuery>();
            services.AddScoped<ICollectionListQuery>(_ => new FakeCollectionListQuery());
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        using var response = await client.GetAsync(new Uri(CollectionPagePath, UriKind.Relative));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }
}
