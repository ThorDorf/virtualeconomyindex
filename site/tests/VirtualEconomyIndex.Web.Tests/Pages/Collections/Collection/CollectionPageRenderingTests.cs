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
    public async Task The_page_shows_the_stage_item_cards_cases_trade_up_paths_and_the_summary()
    {
        var (status, html) = await GetAsync(StandardPage());

        Assert.True(status == HttpStatusCode.OK, html);
        var document = await new HtmlParser().ParseDocumentAsync(html);
        Assert.Equal("$110.00", document.QuerySelector("[data-stage] .price-display__value")!.TextContent);
        Assert.Equal(
            ["/cs2/items/covert-one/", "/cs2/items/classified-one/", "/cs2/items/classified-two/"],
            document.QuerySelectorAll("section[aria-labelledby=collection-items-heading] a.item-card__link").Select(link => link.GetAttribute("href")));
        Assert.Equal("Item covert-unpriced", document.QuerySelector(".item-card__title")!.TextContent);
        Assert.Equal(
            ["Items", "Found in these cases", "Trade-up paths", "Data summary", "Find another item"],
            document.QuerySelectorAll("main h2").Select(heading => heading.TextContent.Trim()));
        Assert.Equal("$90.00", document.QuerySelector("table.data-table tbody tr td:last-child")!.TextContent.Trim());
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
        Assert.Null(document.QuerySelector("[data-stage] .price-display__value"));
        Assert.Single(document.QuerySelectorAll(".item-card__title"));
        Assert.Null(document.QuerySelector("table.data-table"));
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
            services.RemoveAll<IContainerListQuery>();
            services.AddScoped<IContainerListQuery>(_ => new FakeContainerListQuery());
            services.RemoveAll<ICollectionListQuery>();
            services.AddScoped<ICollectionListQuery>(_ => new FakeCollectionListQuery());
        }));
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        using var response = await client.GetAsync(new Uri(CollectionPagePath, UriKind.Relative));
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }
}
