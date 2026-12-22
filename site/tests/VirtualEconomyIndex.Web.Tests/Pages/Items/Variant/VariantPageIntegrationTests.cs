using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Context;
using VirtualEconomyIndex.Domain.Catalogue;
using CatalogueItem = VirtualEconomyIndex.Domain.Catalogue.Item;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

/// <summary>
/// The variant page against the sample database (task WEB-024 step 5, convention W12 b). The sample data has no page state
/// row of page type <c>Variant</c>, so each test writes the row it needs and the class loads the sample data again after it.
/// </summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class VariantPageIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string FieldTestedPath = "/cs2/items/ak-47-redline/field-tested/";

    public async Task InitializeAsync() => await fixture.ResetAsync();

    public async Task DisposeAsync() => await fixture.ResetAsync();

    [Fact]
    public async Task A_noindex_variant_page_has_the_variant_heading_noindex_follow_and_its_own_canonical()
    {
        await SetVariantStateAsync("field-tested", IndexState.NoIndex);
        await SetVariantStateAsync("minimal-wear", IndexState.NoIndex);
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(FieldTestedPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, FieldTestedPath, "noindex, follow", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.Equal("AK-47 | Redline (Field-Tested)", document.QuerySelector("h1")!.TextContent.Trim());
        Assert.NotNull(document.QuerySelector("table.variant-selector"));
        Assert.NotEmpty(document.QuerySelectorAll(".marketplace-comparison-table tbody tr"));
        Assert.DoesNotContain("\"Product\"", html, StringComparison.Ordinal);

        var parentLink = document.QuerySelector("p.parent-item-link a")!;
        Assert.Equal("/cs2/items/ak-47-redline/", parentLink.GetAttribute("href"));
        Assert.Equal("AK-47 | Redline", parentLink.TextContent.Trim());

        var heading = document.QuerySelectorAll("h2").Single(candidate => candidate.TextContent.Trim() == "Other variants");
        var table = heading.ParentElement!.QuerySelector("table")!;
        var rows = table.QuerySelectorAll("tbody tr");
        Assert.True(rows.Length >= 2, "The other variants table lists the variants of the item.");
        var current = rows.Single(row => row.QuerySelector("th")!.TextContent.Trim() == "Field-Tested");
        Assert.Null(current.QuerySelector("th a"));

        // The pages of the other variants are not served here, so nothing links to them.
        Assert.Equal(["/cs2/items/ak-47-redline/minimal-wear/"], table.QuerySelectorAll("tbody th a").Select(link => link.GetAttribute("href")));
    }

    [Fact]
    public async Task An_indexable_variant_with_a_current_price_has_one_product_node_with_an_aggregate_offer()
    {
        await SetVariantStateAsync("field-tested", IndexState.Indexable);
        using var factory = new HostingWebApplicationFactory(
            fixture.ConnectionString,
            new Dictionary<string, string?> { ["StructuredData:VariantProduct:Mode"] = "All" });
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(FieldTestedPath, UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, FieldTestedPath, "index, follow, max-image-preview:large", "public");
        Assert.Equal(1, CountOccurrences(html, "\"@type\":\"Product\""));
        Assert.Contains("\"@type\":\"AggregateOffer\"", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/cs2/items/ak-47-redline/unknown/")]
    [InlineData("/cs2/items/no-such-item/field-tested/")]
    [InlineData("/cs2/items/ak-47-redline/field-tested/?range=1-year")]
    public async Task An_unknown_variant_item_or_range_is_a_404(string path)
    {
        await SetVariantStateAsync("field-tested", IndexState.NoIndex);
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_hidden_variant_page_is_a_404()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(FieldTestedPath, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private static int CountOccurrences(string text, string value)
    {
        var count = 0;
        for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0; index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }

    private async Task SetVariantStateAsync(string variantSlug, IndexState state)
    {
        await using var provider = fixture.CreateServiceProvider(_ => { });
        var database = provider.GetRequiredService<VirtualEconomyIndexDbContext>();
        var itemIdentifier = await database.Set<CatalogueItem>().Where(candidate => candidate.Slug == "ak-47-redline").Select(candidate => candidate.Identifier).SingleAsync();
        var variant = await database.Set<ItemVariant>()
            .SingleAsync(candidate => candidate.Slug == variantSlug && candidate.ItemIdentifier == itemIdentifier);
        database.Set<PageIndexState>().Add(new PageIndexState
        {
            CreatedAtUtc = DatabaseFixture.SampleNowUtc,
            PageType = PageType.Variant,
            GameIdentifier = variant.GameIdentifier,
            EntityIdentifier = variant.Identifier,
            UrlPath = $"/cs2/items/ak-47-redline/{variantSlug}/",
            State = state,
            PassesDataQuality = true,
            ContentChangedAtUtc = DatabaseFixture.SampleNowUtc,
        });
        await database.SaveChangesAsync();
    }
}
