using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools.TradeUpCalculator;

/// <summary>The page in the Web host, with the catalogue of <see cref="FakeTradeUpContractQuery"/> in place of the database.</summary>
[Trait("Category", "Integration")]
public sealed class TradeUpCalculatorIntegrationTests
{
    private const string Path = "/cs2/tools/trade-up-calculator/";

    [Theory]
    [InlineData("")]
    [InlineData("?i1=alpha-input.field-tested:0.12:1.80")]
    [InlineData("?i1-variant=nonsense&i1-float=x&i1-price=y")]
    public async Task Every_form_of_the_page_answers_200_with_the_bare_canonical_and_no_cookie(string query)
    {
        using var hosting = new HostingWebApplicationFactory();
        using var client = CreateClient(hosting);

        using var response = await client.GetAsync(Path + query);
        var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.StartsWith("public, max-age=60, s-maxage=300", string.Join(", ", response.Headers.GetValues("Cache-Control")), StringComparison.Ordinal);
        Assert.EndsWith(Path, document.QuerySelector("link[rel=canonical]")?.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains("index", document.QuerySelector("meta[name=robots]")?.GetAttribute("content") ?? "index", StringComparison.Ordinal);
        Assert.Equal("CS2 trade-up calculator", Assert.Single(document.QuerySelectorAll("h1")).TextContent.Trim());
        Assert.Empty(document.QuerySelectorAll("main form[method=post], main details"));
        Assert.Equal("Skins to put in", document.QuerySelector(".tool__strip h2")!.TextContent);
    }

    [Fact]
    public async Task A_shared_link_of_ten_rows_still_renders_the_worked_example()
    {
        using var hosting = new HostingWebApplicationFactory();
        using var client = CreateClient(hosting);
        var rows = Enumerable.Range(1, 10).Select(number => $"i{number}={(number <= 7 ? "alpha" : "beta")}-input.field-tested:0.19:1.80");

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(Path + "?" + string.Join('&', rows) + "&steam-fee=0"));

        Assert.Equal("+$2.00", document.Answer());
        Assert.Equal(["$18.00", "$20.00", "45.0%"], document.Facts());
        Assert.Equal(10, document.QuerySelectorAll(".trade-up__slot").Length);
        Assert.Equal(2, document.QuerySelectorAll(".wear-slider").Length);
        Assert.Equal(["7", "3"], document.QuerySelectorAll(".trade-up__count").Select(count => count.TextContent.Trim()));
        Assert.Equal(5, document.QuerySelectorAll(".tool-results > li").Length);
        Assert.Contains("35.0% chance", document.QuerySelector(".tool-results a[href='/cs2/items/alpha-one/']")!.TextContent, StringComparison.Ordinal);
    }

    private static HttpClient CreateClient(HostingWebApplicationFactory hosting) =>
        hosting.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddEmptyToolQueries();
            services.AddSingleton<ITradeUpContractQuery>(new FakeTradeUpContractQuery());
            services.AddSingleton<IGameListQuery>(new OneGameListQuery());
        })).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    private sealed class OneGameListQuery : IGameListQuery
    {
        public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new GameListReadModel([new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 10)]));
    }
}
