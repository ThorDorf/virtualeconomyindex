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
        string storedWebsiteUrl = WebsiteUrl,
        string? marketHashName = null,
        string? gameSlug = null)
    {
        var options = new AffiliateDestinationOptions();
        if (configured is not null)
        {
            options.Marketplaces[ConnectorName] = configured;
        }

        return new AffiliateDestinationBuilder(
            new FakeStore(new AffiliateMarketplaceRecord(7, ConnectorName, storedWebsiteUrl, listingUrl, marketHashName, gameSlug)),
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

    private static AffiliateMarketplaceOptions WithListingTemplate(string template) => new()
    {
        Slug = Slug,
        WebsiteUrl = WebsiteUrl,
        ListingUrlTemplate = template,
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

    [Theory]
    [InlineData("AK-47 | Redline (Field-Tested)", "AK-47%20%7C%20Redline%20%28Field-Tested%29")]
    [InlineData("Dreams & Nightmares Case", "Dreams%20%26%20Nightmares%20Case")]
    [InlineData("★ Karambit | Doppler (Factory New)", "%E2%98%85%20Karambit%20%7C%20Doppler%20%28Factory%20New%29")]
    public async Task Listing_url_template_leads_to_the_item_without_an_affiliate_programme(string marketHashName, string encoded)
    {
        var builder = Create(WithListingTemplate("https://sample.example.test/item?appId=730&nameHash={encodedMarketHashName}"), marketHashName: marketHashName);

        var destination = await builder.BuildAsync(Slug, 1, CancellationToken.None);

        Assert.NotNull(destination);
        Assert.Equal("https://sample.example.test/item?appId=730&nameHash=" + encoded, destination.Url.OriginalString);
        Assert.False(destination.IsAffiliateLink);
    }

    [Theory]
    [InlineData("AWP | PAW (Well-Worn)", "awp-paw-well-worn")]
    [InlineData("StatTrak™ AWP | Man-o'-war (Minimal Wear)", "stattrak-awp-man-o-war-minimal-wear")]
    [InlineData("★ Karambit | Doppler (Factory New)", "karambit-doppler-factory-new")]
    [InlineData("Dreams & Nightmares Case", "dreams-nightmares-case")]
    [InlineData("Desert Eagle | Emerald Jörmungandr (Factory New)", "desert-eagle-emerald-j-rmungandr-factory-new")]
    [InlineData("M4A4 | 龍王 (Dragon King) (Field-Tested)", "m4a4-dragon-king-field-tested")]
    [InlineData("Nova | Sobek's Bite (Factory New)", "nova-sobek-s-bite-factory-new")]
    [InlineData("Sawed-Off | Kiss♥Love (Well-Worn)", "sawed-off-kiss-love-well-worn")]
    public async Task Listing_url_template_accepts_the_slug_of_the_market_hash_name(string marketHashName, string slug)
    {
        var builder = Create(WithListingTemplate("https://sample.example.test/{marketHashNameSlug}/item"), marketHashName: marketHashName);

        var destination = await builder.BuildAsync(Slug, 1, CancellationToken.None);

        Assert.Equal($"https://sample.example.test/{slug}/item", destination?.Url.OriginalString);
    }

    [Theory]
    [InlineData("rust", "https://sample.example.test/rust/crate-box/item")]
    [InlineData("cs2", "https://sample.example.test/crate-box/item")]
    [InlineData(null, "https://sample.example.test/crate-box/item")]
    public async Task A_game_with_its_own_listing_template_uses_it(string? gameSlug, string expected)
    {
        var configured = WithListingTemplate("https://sample.example.test/{marketHashNameSlug}/item");
        configured.GameListingUrlTemplates["rust"] = "https://sample.example.test/rust/{marketHashNameSlug}/item";
        var builder = Create(configured, marketHashName: "Crate Box", gameSlug: gameSlug);

        var destination = await builder.BuildAsync(Slug, 1, CancellationToken.None);

        Assert.Equal(expected, destination?.Url.OriginalString);
    }

    [Fact]
    public async Task Affiliate_template_is_applied_to_the_filled_listing_url_template()
    {
        var configured = Enabled("{listingUrl}&ref=sample");
        configured.ListingUrlTemplate = "https://sample.example.test/item?nameHash={encodedMarketHashName}";
        var builder = Create(configured, marketHashName: "Fracture Case");

        var destination = await builder.BuildAsync(Slug, 1, CancellationToken.None);

        Assert.NotNull(destination);
        Assert.Equal("https://sample.example.test/item?nameHash=Fracture%20Case&ref=sample", destination.Url.OriginalString);
        Assert.True(destination.IsAffiliateLink);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("龍王")]
    public async Task Without_a_usable_name_the_stored_listing_url_is_used(string? marketHashName)
    {
        var builder = Create(WithListingTemplate("https://sample.example.test/{marketHashNameSlug}/item"), marketHashName: marketHashName);

        var destination = await builder.BuildAsync(Slug, 1, CancellationToken.None);

        Assert.Equal(ListingUrl, destination?.Url.OriginalString);
    }

    [Fact]
    public async Task Listing_url_template_on_another_host_is_rejected()
    {
        var builder = Create(WithListingTemplate("https://evil.example.test/{marketHashNameSlug}"), marketHashName: "Fracture Case");

        Assert.Null(await builder.BuildAsync(Slug, 1, CancellationToken.None));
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
