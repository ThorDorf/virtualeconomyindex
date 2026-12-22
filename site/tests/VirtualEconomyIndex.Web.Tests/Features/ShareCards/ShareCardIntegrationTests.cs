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
    [InlineData("/images/share-cards/cs2/cases/ak-47-redline.png")]
    [InlineData("/images/share-cards/indexes/not-an-index.png")]
    public async Task There_is_no_card_without_a_page(string card)
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(card, UriKind.Relative));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task When_a_card_cannot_be_drawn_the_picture_of_the_site_is_shown()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var broken = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<ISvgRasteriser, BrokenRasteriser>())));
        using var client = broken.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/images/share-cards/cs2/items/ak-47-redline.png", UriKind.Relative));

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.StartsWith("/images/", response.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    private sealed class BrokenRasteriser : ISvgRasteriser
    {
        public Task<byte[]> RenderPngAsync(string svgDocument, int widthPixels, int heightPixels, CancellationToken cancellationToken) =>
            throw new DllNotFoundException("libSkiaSharp");
    }
}
