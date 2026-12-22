using AngleSharp.Html.Parser;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Movers.List;

/// <summary>The movers pages against the sample database (task WEB-032, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class MoversPageIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string GainersPath = "/cs2/movers/gainers/";

    public async Task InitializeAsync() => await fixture.ResetAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("")]
    [InlineData("?window=7-days")]
    public async Task The_gainers_page_is_a_public_page_with_a_ranked_table(string queryString)
    {
        await AddPageStateAsync();
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(GainersPath + queryString, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, GainersPath, "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        var rows = document.QuerySelectorAll(".data-table tbody tr");
        Assert.True(rows.Length >= 10, $"Expected at least 10 rows, found {rows.Length}.");
        Assert.Equal("1", rows[0].QuerySelector("th")!.TextContent.Trim());
        Assert.StartsWith("/cs2/items/", rows[0].QuerySelector("a")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Contains(document.QuerySelectorAll("main a"), link => link.GetAttribute("href") == "/cs2/movers/losers/");
    }

    private async Task AddPageStateAsync()
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var gameIdentifier = await database.Set<Game>().Where(game => game.Slug == "cs2").Select(game => game.Identifier).SingleAsync();
        database.Set<PageIndexState>().Add(new PageIndexState
        {
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            PageType = PageType.Movers,
            GameIdentifier = gameIdentifier,
            EntityIdentifier = gameIdentifier,
            UrlPath = GainersPath,
            State = IndexState.Indexable,
            PassesDataQuality = true,
            ContentChangedAtUtc = DatabaseFixture.SampleNowUtc,
        });
        await database.SaveChangesAsync();
    }
}
