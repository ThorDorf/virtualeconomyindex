using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using AngleSharp.Html.Parser;
using Microsoft.Extensions.DependencyInjection;
using MySqlConnector;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Containers.Case;

/// <summary>The case page against the sample database (task WEB-027 step 5, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class CasePageIntegrationTests(DatabaseFixture fixture)
{
    private const string KilowattPath = "/cs2/cases/kilowatt-case/";

    [Fact]
    public async Task The_case_page_is_a_public_page_with_price_expected_value_and_marketplaces_and_no_product_node()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(KilowattPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, KilowattPath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("Kilowatt Case", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.NotNull(document.QuerySelector("[data-stage] .price-display--large .price-display__value"));
        Assert.NotEmpty(document.QuerySelectorAll(".marketplace-comparison-table tbody tr"));
        // The sentence stands with the label: always when a link earns a commission, never without one.
        Assert.Equal(document.QuerySelector(".affiliate-label") is not null, document.QuerySelector("p.affiliate-disclosure") is not null);
        Assert.Equal(
            ["Rare Special Item", "Covert", "Classified", "Restricted", "Mil-Spec"],
            document.QuerySelectorAll(".case-contents__tier h3").Select(heading => heading.TextContent.Trim()));
        Assert.NotEmpty(document.QuerySelectorAll(".case-contents a.item-card__link[href^='/cs2/items/']"));
        Assert.All(document.QuerySelectorAll(".marketplace-comparison-table a.button"), link => Assert.StartsWith("/go/", link.GetAttribute("href"), StringComparison.Ordinal));
        // The button leads to the cheapest offer; the calculator is a link further down.
        Assert.Contains("/cs2/tools/case-expected-value/?case=", html, StringComparison.Ordinal);
        Assert.StartsWith("/go/", document.QuerySelector("a.item-stage__button")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.NotNull(document.QuerySelector("[data-stage] .stage-graph"));
        Assert.NotEmpty(document.QuerySelectorAll("section[aria-labelledby=related-cases-heading] a.item-card__link[href^='/cs2/cases/']"));
        await BreadcrumbAssertions.AssertLinksOnlyServedPagesAsync(client, document);
        Assert.DoesNotContain("\"Product\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("open now", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task The_chances_of_the_rarities_add_up_to_all_openings()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri(KilowattPath, UriKind.Relative)));

        var chances = document.QuerySelectorAll(".case-contents__tier")
            .Select(tier => Regex.Match(tier.TextContent, @"([0-9.]+)% of openings").Groups[1].Value)
            .Select(value => decimal.Parse(value, CultureInfo.InvariantCulture))
            .ToList();
        Assert.Equal(5, chances.Count);
        Assert.InRange(chances.Sum(), 99.9m, 100.1m);
    }

    /// <summary>The title and the description promise an expected value only on a page that shows one.</summary>
    [Fact]
    public async Task The_title_promises_an_expected_value_only_when_the_page_shows_one()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();
        await AssertPromiseAsync(client, isShown: true);

        // One connection throughout, because the temporary table that keeps the rows lives as long as its connection.
        await using var connection = new MySqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await ExecuteAsync(new MySqlCommand("CREATE TEMPORARY TABLE kept_valuations SELECT * FROM container_valuation_daily", connection));
        await ExecuteAsync(new MySqlCommand("DELETE FROM container_valuation_daily", connection));
        try
        {
            using var factoryWithoutValuation = new HostingWebApplicationFactory(fixture.ConnectionString);
            using var clientWithoutValuation = factoryWithoutValuation.CreateClient();
            await AssertPromiseAsync(clientWithoutValuation, isShown: false);
        }
        finally
        {
            await ExecuteAsync(new MySqlCommand("INSERT INTO container_valuation_daily SELECT * FROM kept_valuations", connection));
        }
    }

    [Theory]
    [InlineData("/cs2/cases/no-such-case/")]
    [InlineData("/cs2/cases/ak-47-redline/")]
    [InlineData("/cs2/cases/kilowatt-case/?range=1-year")]
    public async Task An_unknown_case_an_item_that_is_no_container_or_an_unknown_range_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static async Task AssertPromiseAsync(HttpClient client, bool isShown)
    {
        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri(KilowattPath, UriKind.Relative)));
        var description = document.QuerySelector("meta[name=description]")!.GetAttribute("content")!;

        Assert.Equal(isShown, document.QuerySelectorAll("h2").Any(heading => heading.TextContent.Trim() == "Expected value"));
        Assert.Equal(isShown, document.Title!.Contains("Expected Value", StringComparison.Ordinal));
        Assert.Equal(isShown, description.Contains("expected value", StringComparison.Ordinal));
    }

    private static async Task ExecuteAsync(MySqlCommand command)
    {
        await using (command)
        {
            await command.ExecuteNonQueryAsync();
        }
    }
}
