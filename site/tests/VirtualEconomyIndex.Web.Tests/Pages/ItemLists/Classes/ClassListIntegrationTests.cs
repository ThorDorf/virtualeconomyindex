using System.Net;
using AngleSharp.Html.Parser;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemLists.Classes;

/// <summary>The sticker list and a sticker page against the sample database (task WEB-025, convention W12 b).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ClassListIntegrationTests(DatabaseFixture fixture)
{
    [Fact]
    public async Task The_sticker_list_offers_its_filters_and_a_finish_keeps_its_stickers()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/cs2/stickers/?finish=foil", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/cs2/stickers/", "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        Assert.NotNull(document.QuerySelector("form select[name='tournament']"));
        Assert.NotNull(document.QuerySelector("form select[name='team']"));
        Assert.Equal("foil", document.QuerySelector("form select[name='finish'] option[selected]")?.GetAttribute("value"));
        Assert.NotNull(document.QuerySelector(".item-grid a[href='/cs2/items/sticker-crown-foil/']"));
        Assert.Null(document.QuerySelector(".item-grid a[href='/cs2/items/sticker-howling-dawn/']"));
    }

    [Fact]
    public async Task A_team_without_a_sticker_is_not_found_and_rifles_have_no_class_filter()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var team = await client.GetAsync(new Uri("/cs2/stickers/?team=fnatic", UriKind.Relative));
        var rifles = await client.GetStringAsync(new Uri("/cs2/rifles/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, team.StatusCode);
        Assert.DoesNotContain("name=\"tournament\"", rifles, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_sticker_page_has_no_exterior_choice_and_no_wear_range()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(new Uri("/cs2/items/sticker-crown-foil/", UriKind.Relative));

        Assert.Null(new HtmlParser().ParseDocument(html).QuerySelector("[class*='variant-selector']"));
        Assert.DoesNotContain("Wear range", html, StringComparison.OrdinalIgnoreCase);
    }
}
