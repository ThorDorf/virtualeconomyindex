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
        Assert.Equal(10, document.QuerySelectorAll("form.calculator fieldset").Length);
        Assert.Empty(document.QuerySelectorAll("form[method=post]"));
        Assert.Contains("five Covert skins", document.QuerySelector("form.calculator")!.TextContent, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_shared_link_renders_the_worked_example()
    {
        using var hosting = new HostingWebApplicationFactory();
        using var client = CreateClient(hosting);
        var rows = Enumerable.Range(1, 10).Select(number => $"i{number}={(number <= 7 ? "alpha" : "beta")}-input.field-tested:0.19:1.80");

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(Path + "?" + string.Join('&', rows)));

        Assert.Equal("+$2.00", document.QuerySelector(".calculator__answer-value")!.TextContent);
        Assert.Equal(["$18.00", "$20.00", "+11.1%", "45.0%", "0.1757"], document.QuerySelectorAll(".calculator__facts dd").Select(fact => fact.TextContent.Trim()));
        var table = document.QuerySelector("table.data-table")!;
        Assert.Equal(["35.0%", "35.0%", "10.0%", "10.0%", "10.0%"], table.QuerySelectorAll("tbody tr").Select(row => row.Children[1].TextContent.Trim()));
        Assert.Equal("/cs2/items/alpha-one/", table.QuerySelector("tbody a")!.GetAttribute("href"));
        Assert.Equal("35.0% chance, Minimal Wear", document.QuerySelectorAll(".item-card").Single(card => card.QuerySelector("a")!.GetAttribute("href") == "/cs2/items/alpha-one/").QuerySelector(".item-card__note")!.TextContent);
        Assert.True(document.QuerySelector(".calculator__more")!.HasAttribute("open"));
        Assert.Contains("0.1405", table.TextContent, StringComparison.Ordinal);
        Assert.Contains("Minimal Wear, The Sample Collection 1", table.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_options_show_what_the_page_calculates_with()
    {
        using var hosting = new HostingWebApplicationFactory();
        using var client = CreateClient(hosting);

        // Empty rows are filled from the row above unless the visitor switches that off; the Steam fee is off until asked for.
        var blank = new HtmlParser().ParseDocument(await client.GetStringAsync(Path));
        Assert.True(blank.QuerySelector("input[name=fill-rows]")!.HasAttribute("checked"));
        Assert.False(blank.QuerySelector("input[name=steam-fee]")!.HasAttribute("checked"));
        Assert.False(blank.QuerySelector(".calculator__more")!.HasAttribute("open"));

        var asked = new HtmlParser().ParseDocument(await client.GetStringAsync(Path + "?i1-variant=nonsense&steam-fee=1"));
        Assert.False(asked.QuerySelector("input[name=fill-rows]")!.HasAttribute("checked"));
        Assert.True(asked.QuerySelector("input[name=steam-fee]")!.HasAttribute("checked"));
    }

    private static HttpClient CreateClient(HostingWebApplicationFactory hosting) =>
        hosting.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<ITradeUpContractQuery>(new FakeTradeUpContractQuery());
            services.AddSingleton<IGameListQuery>(new OneGameListQuery());
        })).CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });

    private sealed class OneGameListQuery : IGameListQuery
    {
        public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new GameListReadModel([new GameListEntryReadModel(1, "cs2", "Counter-Strike 2", "CS2", 10)]));
    }
}
