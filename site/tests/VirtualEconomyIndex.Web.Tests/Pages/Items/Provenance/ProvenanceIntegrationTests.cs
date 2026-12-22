using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Provenance;

/// <summary>The sections of task WEB-022 on the item page against the sample database.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ProvenanceIntegrationTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task A_skin_shows_its_wear_range_its_case_and_collection_and_its_index()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(new Uri("/cs2/items/ak-47-redline/", UriKind.Relative));
        var document = new HtmlParser().ParseDocument(html);

        Assert.Equal(
            ["0.10", "0.70"],
            document.QuerySelectorAll("section[aria-labelledby=wear-range-heading] .statistic-tile__value").Select(value => value.TextContent.Trim()));
        var containedIn = document.QuerySelector("section[aria-labelledby=contained-in-heading]")!;
        Assert.NotNull(containedIn.QuerySelector("a[href='/cs2/cases/operation-phoenix-weapon-case/']"));
        Assert.Contains("The Phoenix Collection", containedIn.TextContent, StringComparison.Ordinal);
        Assert.NotNull(containedIn.QuerySelector("a[href='/methodology/case-expected-value/']"));
        Assert.Contains("5.0%", document.QuerySelector("section[aria-labelledby=index-membership-heading]")!.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("open now", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task A_sticker_has_no_wear_range()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(new Uri("/cs2/items/sticker-crown-foil/", UriKind.Relative));

        Assert.DoesNotContain("wear-range-heading", html, StringComparison.Ordinal);
    }
}
