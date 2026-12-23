using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Comparison;

/// <summary>"Compare with" on the item page and the variant page against the sample database (task WEB-075).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ItemComparisonIntegrationTests(DatabaseFixture fixture) : IAsyncLifetime
{
    private const string RedlinePath = "/cs2/items/ak-47-redline/";

    public Task InitializeAsync() => fixture.ResetAsync();

    public Task DisposeAsync() => fixture.ResetAsync();

    [Fact]
    public async Task Every_picture_is_a_link_that_draws_two_lines_without_script_and_is_not_indexed()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();
        var page = await ReadAsync(client, RedlinePath);
        Assert.Equal("index, follow, max-image-preview:large", Robots(page));
        Assert.Equal(2, page.QuerySelectorAll("#comparison .comparison-chart__line").Length);

        var address = page.QuerySelector("#comparison .item-comparison__choices li:last-child a")!.GetAttribute("href")!;
        Assert.StartsWith(RedlinePath + "?compare=", address, StringComparison.Ordinal);
        var compared = await ReadAsync(client, address.Split('#')[0]);

        Assert.StartsWith("noindex", Robots(compared), StringComparison.Ordinal);
        Assert.EndsWith(RedlinePath, compared.QuerySelector("link[rel=canonical]")!.GetAttribute("href"), StringComparison.Ordinal);
        Assert.Equal(address, compared.QuerySelector("#comparison [aria-current]")!.GetAttribute("href"));
        Assert.Equal(2, compared.QuerySelectorAll("#comparison .comparison-chart__line").Length);
        Assert.Contains("compare=", compared.QuerySelector(".item-stage__actions .choice-control a")!.GetAttribute("href"), StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_unknown_item_keeps_the_page_and_a_variant_page_compares_too()
    {
        await fixture.SetVariantStateAsync("field-tested", IndexState.Indexable);
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var unknown = await ReadAsync(client, RedlinePath + "?compare=no-such-item");
        Assert.StartsWith("noindex", Robots(unknown), StringComparison.Ordinal);
        Assert.Null(unknown.QuerySelector("#comparison .comparison-chart"));

        var address = unknown.QuerySelector("#comparison .item-comparison__choices a")!.GetAttribute("href")!;
        var query = address[address.IndexOf('?', StringComparison.Ordinal)..].Split('#')[0];
        var variant = await ReadAsync(client, RedlinePath + "field-tested/" + query);
        Assert.StartsWith("noindex", Robots(variant), StringComparison.Ordinal);
        Assert.StartsWith(RedlinePath + "field-tested/?compare=", variant.QuerySelector("#comparison [aria-current]")!.GetAttribute("href"), StringComparison.Ordinal);
    }

    private static string? Robots(IHtmlDocument page) => page.QuerySelector("meta[name=robots]")!.GetAttribute("content");

    private static async Task<IHtmlDocument> ReadAsync(HttpClient client, string address)
    {
        using var response = await client.GetAsync(new Uri(address, UriKind.Relative));
        response.EnsureSuccessStatusCode();
        return new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());
    }
}
