using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Marketplaces.Comparison;

/// <summary>Two marketplaces side by side against the sample database (task WEB-038).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MarketplaceComparisonIntegrationTests(DatabaseFixture fixture)
{
    private const string Path = "/marketplaces/skinport-vs-waxpeer/";

    [Fact]
    public async Task The_comparison_is_a_public_page_with_two_stages_the_rounds_and_the_gaps()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(Path, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, Path, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal(["Skinport", "Waxpeer"], document.QuerySelectorAll(".stage-pair h2").Select(heading => heading.TextContent.Trim()));
        Assert.All(document.QuerySelectorAll(".stage-pair .price-display__value"), number => Assert.Matches(@"^\d+\.\d%$", number.TextContent));
        var rounds = document.QuerySelectorAll(".duel-round");
        Assert.InRange(rounds.Length, 2, 6);
        Assert.All(rounds, round => Assert.InRange(round.QuerySelectorAll(".duel-round__number--better").Length, 0, 1));
        Assert.Contains(rounds, round => round.QuerySelector("h3")!.TextContent == "Prices we track");

        // Skinport's seller fee varies, so it stands in words.
        Assert.Contains("Seller fee. Skinport: ", document.QuerySelector(".duel-rounds")!.TextContent, StringComparison.Ordinal);
        Assert.NotEmpty(document.QuerySelectorAll("#comparison-prices-heading ~ .price-history-table tbody tr"));
        Assert.NotNull(document.QuerySelector("a[href='/marketplaces/skinport/']"));
        Assert.NotNull(document.QuerySelector("a[href='/marketplaces/waxpeer/']"));
    }

    [Fact]
    public async Task The_other_order_redirects_permanently()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/marketplaces/waxpeer-vs-skinport/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal(Path, response.Headers.Location!.OriginalString);
    }

    [Theory]
    [InlineData("/marketplaces/skinport-vs-skinport/")]
    [InlineData("/marketplaces/no-such-marketplace-vs-skinport/")]
    public async Task The_same_or_an_unknown_marketplace_is_a_404(string path)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Theory]
    [InlineData("NoIndex", HttpStatusCode.OK)]
    [InlineData("Hidden", HttpStatusCode.NotFound)]
    public async Task The_stored_state_of_the_pair_decides_whether_it_is_served_and_indexed(string state, HttpStatusCode expected)
    {
        await SetStateAsync(state);
        try
        {
            using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
            using var client = factory.CreateClient();

            using var response = await client.GetAsync(new Uri(Path, UriKind.Relative));
            var listHtml = await client.GetStringAsync(new Uri("/marketplaces/", UriKind.Relative));
            var profileHtml = await client.GetStringAsync(new Uri("/marketplaces/skinport/", UriKind.Relative));

            Assert.Equal(expected, response.StatusCode);
            if (expected == HttpStatusCode.OK)
            {
                var document = await new HtmlParser().ParseDocumentAsync(await response.Content.ReadAsStringAsync());
                Assert.StartsWith("noindex", document.QuerySelector("meta[name='robots']")!.GetAttribute("content"), StringComparison.Ordinal);
                Assert.Contains($"href=\"{Path}\"", profileHtml, StringComparison.Ordinal);
            }
            else
            {
                Assert.DoesNotContain($"href=\"{Path}\"", listHtml, StringComparison.Ordinal);
                Assert.DoesNotContain($"href=\"{Path}\"", profileHtml, StringComparison.Ordinal);
            }
        }
        finally
        {
            await SetStateAsync("Indexable");
        }
    }

    private async Task SetStateAsync(string state)
    {
        await using var context = fixture.CreateContext();
        await context.Database.ExecuteSqlAsync($"UPDATE page_index_states SET state = {state} WHERE url_path = {Path}");
    }
}
