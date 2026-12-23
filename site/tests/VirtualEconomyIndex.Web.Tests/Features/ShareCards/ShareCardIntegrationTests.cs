using System.Buffers.Binary;
using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Data.Imaging;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Features.ShareCards;

/// <summary>The pictures of links to an item, a case and an index, against the sample database.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ShareCardIntegrationTests(DatabaseFixture fixture)
{
    [Theory]
    [InlineData("/cs2/items/ak-47-redline/", "/images/share-cards/cs2/items/ak-47-redline.png")]
    [InlineData("/cs2/items/ak-47-redline/stattrak-field-tested/", "/images/share-cards/cs2/items/ak-47-redline/stattrak-field-tested.png")]
    [InlineData("/cs2/cases/kilowatt-case/", "/images/share-cards/cs2/cases/kilowatt-case.png")]
    [InlineData("/indexes/cs2-100/", "/images/share-cards/indexes/cs2-100.png")]
    public async Task A_page_names_its_card_and_the_card_is_a_picture_of_1200_by_630(string page, string card)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri(page, UriKind.Relative)));
        Assert.EndsWith(card, document.QuerySelector("meta[property='og:image']")!.GetAttribute("content"), StringComparison.Ordinal);

        using var response = await client.GetAsync(new Uri(card, UriKind.Relative));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(TimeSpan.FromDays(1), response.Headers.CacheControl?.MaxAge);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        var picture = await response.Content.ReadAsByteArrayAsync();
        Assert.Equal((1200, 630), (BinaryPrimitives.ReadInt32BigEndian(picture.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(picture.AsSpan(20))));
    }

    [Theory]
    [InlineData("/images/share-cards/cs2/items/not-an-item.png")]
    [InlineData("/images/share-cards/cs2/items/ak-47-redline/not-a-variant.png")]
    [InlineData("/images/share-cards/cs2/cases/ak-47-redline.png")]
    [InlineData("/images/share-cards/indexes/not-an-index.png")]
    [InlineData("/images/share-cards/cs2/higher-or-lower/11.png")]
    [InlineData("/images/share-cards/mtg/higher-or-lower/1111111111.png")]
    public async Task There_is_no_card_without_a_page(string card)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(card, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task A_finished_price_game_has_a_card()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/images/share-cards/cs2/higher-or-lower/1101110111.png", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("image/png", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task A_card_that_could_not_be_drawn_is_the_picture_of_the_site_until_it_can()
    {
        var rasteriser = new FailingOnceRasteriser();
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var replaced = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<ISvgRasteriser>(rasteriser))));
        using var client = replaced.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        const string Card = "/images/share-cards/cs2/items/ak-47-redline.png";

        using var failed = await client.GetAsync(new Uri(Card, UriKind.Relative));
        Assert.Equal(HttpStatusCode.Found, failed.StatusCode);
        Assert.StartsWith("/images/", failed.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.True(failed.Headers.CacheControl?.NoStore);

        foreach (var query in new[] { "", "", "?x=1", "?x=2" })
        {
            using var drawn = await client.GetAsync(new Uri(Card + query, UriKind.Relative));
            Assert.Equal(HttpStatusCode.OK, drawn.StatusCode);
        }

        Assert.Equal(2, rasteriser.Calls); // Failed once, drawn once, then served from the cache whatever the query string.
    }

    [Fact]
    public async Task While_the_feature_is_off_pages_name_the_picture_of_the_site_and_there_are_no_cards()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var off = factory.WithWebHostBuilder(builder => builder.UseSetting("Features:ShareCards", "false"));
        using var client = off.CreateClient();

        Assert.DoesNotContain("/images/share-cards/", await client.GetStringAsync(new Uri("/cs2/items/ak-47-redline/", UriKind.Relative)), StringComparison.Ordinal);
        using var response = await client.GetAsync(new Uri("/images/share-cards/cs2/items/ak-47-redline.png", UriKind.Relative));
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private sealed class FailingOnceRasteriser : ISvgRasteriser
    {
        public int Calls { get; private set; }

        public Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken) =>
            ++Calls == 1 ? throw new DllNotFoundException("libSkiaSharp") : Task.FromResult<byte[]>([1]);
    }
}
