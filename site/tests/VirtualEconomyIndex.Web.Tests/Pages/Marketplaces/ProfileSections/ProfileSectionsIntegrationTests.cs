using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Features.Content.Documents;
using VirtualEconomyIndex.Web.Features.Content.FrontMatter;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Glossary.Terms;

namespace VirtualEconomyIndex.Web.Tests.Pages.Marketplaces.ProfileSections;

/// <summary>Our text and the way to the profit calculator on the marketplace profile (task WEB-037).</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ProfileSectionsIntegrationTests(DatabaseFixture fixture)
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_profile_shows_our_text_when_there_is_one_and_always_the_calculator_with_this_marketplace(bool hasText)
    {
        using var baseFactory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddScoped<IContentDocumentService>(_ => new FakeDocuments(hasText))));
        using var client = factory.CreateClient();

        var html = await client.GetStringAsync(new Uri("/marketplaces/skinport/", UriKind.Relative));

        var document = new HtmlParser().ParseDocument(html);
        Assert.NotNull(document.QuerySelector("main a[href='/cs2/tools/profit-calculator/?sell=skinport']"));
        Assert.Equal(hasText ? "Our text." : null, document.QuerySelector("#marketplace-text .prose p")?.TextContent);
        Assert.Equal(hasText ? "2026-12-22" : null, document.QuerySelector("#marketplace-text time")?.GetAttribute("datetime"));
        Assert.DoesNotContain("FAQPage", html, StringComparison.Ordinal);

        // Skinport's seller fee has steps, so no sum of an example sale would be true.
        Assert.Null(document.QuerySelector("#marketplace-sale"));
    }

    [Fact]
    public async Task A_marketplace_with_one_seller_fee_shows_what_is_left_of_a_sale()
    {
        using var factory = new HostingWebApplicationFactory(fixture.ConnectionString);
        using var client = factory.CreateClient();

        var document = new HtmlParser().ParseDocument(await client.GetStringAsync(new Uri("/marketplaces/steam-community-market/", UriKind.Relative)));

        // The Steam fee is added to what the seller asks: 86.97 and its fees make 100.
        var sale = document.QuerySelector("#marketplace-sale")!;
        Assert.Equal("Sell for $100.00, keep $86.97", sale.QuerySelector("h2")!.TextContent);
        Assert.Equal("86.97%", sale.QuerySelector(".share-bars rect")!.GetAttribute("width"));
        Assert.Contains("Steam Wallet", sale.TextContent, StringComparison.Ordinal);
    }

    private sealed class FakeDocuments(bool hasText) : IContentDocumentService
    {
        public Task<ContentDocument?> GetByUrlPathAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(hasText && urlPath == "/marketplaces/skinport/" ? Text(urlPath) : null);

        public Task<IReadOnlyList<ContentSummary>> ListAsync(ContentType contentType, int pageNumber, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ContentSummary>>([]);

        private static ContentDocument Text(string urlPath) => new(
            new ContentFrontMatter
            {
                Title = "Skinport",
                Slug = "skinport",
                Description = "Skinport.",
                Type = ContentFileType.Marketplace,
                Status = ContentStatus.Published,
                Game = ContentGame.Cs2,
            },
            GlossaryTestSupport.Body(GlossaryTestSupport.Paragraph("Our text.")),
            urlPath,
            new DateTime(2026, 12, 22, 0, 0, 0, DateTimeKind.Utc));
    }
}
