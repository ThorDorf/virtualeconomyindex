using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Destinations;

public sealed class AffiliateDestinationBuilderTests
{
    private const string ConnectorName = "Sample";
    private const string Slug = "sample";
    private const string WebsiteUrl = "https://sample.example.test/";
    private const string ListingUrl = "https://sample.example.test/item/abc?x=1&y=2";

    private sealed class FakeStore(AffiliateMarketplaceRecord? record) : IAffiliateMarketplaceStore
    {
        public string? RequestedSlug { get; private set; }

        public Task<AffiliateMarketplaceRecord?> FindAsync(string marketplaceSlug, int? variantIdentifier, CancellationToken cancellationToken)
        {
            RequestedSlug = marketplaceSlug;
            return Task.FromResult(record is not null && marketplaceSlug == Slug ? record : null);
        }
    }

    private static AffiliateDestinationBuilder Create(
        AffiliateMarketplaceOptions? configured,
        string? listingUrl = ListingUrl,
        string storedWebsiteUrl = WebsiteUrl)
    {
        var options = new AffiliateDestinationOptions();
        if (configured is not null)
        {
            options.Marketplaces[ConnectorName] = configured;
        }

        return new AffiliateDestinationBuilder(
            new FakeStore(new AffiliateMarketplaceRecord(7, ConnectorName, storedWebsiteUrl, listingUrl)),
            Options.Create(options),
            NullLogger<AffiliateDestinationBuilder>.Instance);
    }

    private static AffiliateMarketplaceOptions Enabled(string template, params string[] hosts) => new()
    {
        Slug = Slug,
        WebsiteUrl = WebsiteUrl,
        AffiliateEnabled = true,
        AffiliateUrlTemplate = template,
        AffiliateAllowedHosts = [.. hosts],
    };

    [Fact]
    public async Task Listing_url_placeholder_is_replaced_without_encoding()
    {
        var builder = Create(Enabled("{listingUrl}&ref=sample"));

        var destination = await builder.BuildAsync(Slug, 1, CancellationToken.None);

        Assert.NotNull(destination);
        Assert.Equal(ListingUrl + "&ref=sample", destination.Url.OriginalString);
        Assert.True(destination.IsAffiliateLink);
        Assert.Equal((short)7, destination.MarketplaceIdentifier);
    }

    [Fact]
    public async Task Encoded_listing_url_placeholder_is_percent_encoded()
    {
        var builder = Create(Enabled("https://sample.example.test/out?to={encodedListingUrl}"));

        var destination = await builder.BuildAsync(Slug, 1, CancellationToken.None);

        Assert.NotNull(destination);
        Assert.Equal("https://sample.example.test/out?to=https%3A%2F%2Fsample.example.test%2Fitem%2Fabc%3Fx%3D1%26y%3D2", destination.Url.OriginalString);
    }

    [Fact]
    public async Task Website_url_placeholder_is_replaced()
    {
        var builder = Create(Enabled("{websiteUrl}partner/abc"));

        var destination = await builder.BuildAsync(Slug, null, CancellationToken.None);

        Assert.NotNull(destination);
        Assert.Equal("https://sample.example.test/partner/abc", destination.Url.OriginalString);
        Assert.True(destination.IsAffiliateLink);
    }

    [Fact]
    public async Task Without_a_listing_url_the_website_is_the_base()
    {
        var builder = Create(Enabled("{listingUrl}?ref=sample"), listingUrl: null);

        var destination = await builder.BuildAsync(Slug, 1, CancellationToken.None);

        Assert.NotNull(destination);
        Assert.Equal(WebsiteUrl + "?ref=sample", destination.Url.OriginalString);
    }

    [Fact]
    public async Task Disabled_programme_returns_the_plain_listing_url()
    {
        var configured = Enabled("{listingUrl}&ref=sample");
        configured.AffiliateEnabled = false;
        var builder = Create(configured);

        var destination = await builder.BuildAsync(Slug, 1, CancellationToken.None);

        Assert.NotNull(destination);
        Assert.Equal(ListingUrl, destination.Url.OriginalString);
        Assert.False(destination.IsAffiliateLink);
    }

    [Fact]
    public async Task Enabled_programme_without_a_template_returns_the_plain_base()
    {
        var builder = Create(Enabled(string.Empty));

        var destination = await builder.BuildAsync(Slug, 1, CancellationToken.None);

        Assert.NotNull(destination);
        Assert.Equal(ListingUrl, destination.Url.OriginalString);
        Assert.False(destination.IsAffiliateLink);
    }

    [Fact]
    public async Task Marketplace_without_configuration_uses_the_stored_website()
    {
        var builder = Create(configured: null, listingUrl: null);

        var destination = await builder.BuildAsync(Slug, null, CancellationToken.None);

        Assert.NotNull(destination);
        Assert.Equal(WebsiteUrl, destination.Url.OriginalString);
        Assert.False(destination.IsAffiliateLink);
    }

    [Fact]
    public async Task Unknown_slug_returns_null()
    {
        var builder = Create(Enabled("{listingUrl}"));

        Assert.Null(await builder.BuildAsync("unknown", null, CancellationToken.None));
    }

    [Theory]
    [InlineData("https://evil.example.test/?u={listingUrl}")]
    [InlineData("http://sample.example.test/?u={listingUrl}")]
    [InlineData("//sample.example.test/?u={listingUrl}")]
    [InlineData("javascript:alert(1)")]
    public async Task Template_result_with_a_wrong_scheme_or_host_is_rejected(string template)
    {
        var builder = Create(Enabled(template));

        Assert.Null(await builder.BuildAsync(Slug, 1, CancellationToken.None));
    }

    [Fact]
    public async Task Listing_url_on_another_host_is_rejected_unless_the_host_is_allowed()
    {
        const string trackedListing = "https://tracker.example.test/item/abc";

        var rejected = Create(Enabled("{listingUrl}"), trackedListing);
        var allowed = Create(Enabled("{listingUrl}", "sample.example.test", "TRACKER.example.test"), trackedListing);

        Assert.Null(await rejected.BuildAsync(Slug, 1, CancellationToken.None));
        var destination = await allowed.BuildAsync(Slug, 1, CancellationToken.None);
        Assert.NotNull(destination);
        Assert.Equal(trackedListing, destination.Url.OriginalString);
    }

    [Fact]
    public async Task Plain_listing_url_with_a_wrong_scheme_is_rejected()
    {
        var builder = Create(configured: null, listingUrl: "http://sample.example.test/item/abc");

        Assert.Null(await builder.BuildAsync(Slug, 1, CancellationToken.None));
    }

    [Fact]
    public async Task The_slug_is_only_used_to_look_up_the_marketplace_never_copied_into_the_url()
    {
        var store = new FakeStore(new AffiliateMarketplaceRecord(7, ConnectorName, WebsiteUrl, null));
        var builder = new AffiliateDestinationBuilder(store, Options.Create(new AffiliateDestinationOptions()), NullLogger<AffiliateDestinationBuilder>.Instance);

        var destination = await builder.BuildAsync(Slug, null, CancellationToken.None);

        Assert.Equal(Slug, store.RequestedSlug);
        Assert.Equal(WebsiteUrl, destination?.Url.OriginalString);
    }
}
