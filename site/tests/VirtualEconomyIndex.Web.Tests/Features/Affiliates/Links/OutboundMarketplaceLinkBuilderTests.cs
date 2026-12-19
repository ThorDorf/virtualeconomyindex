using System.Globalization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Features.Affiliates.Destinations;
using VirtualEconomyIndex.Web.Features.Affiliates.Links;
using VirtualEconomyIndex.Web.Features.Affiliates.Redirect;
using VirtualEconomyIndex.Web.Hosting;
using LinksResource = VirtualEconomyIndex.Web.Features.Affiliates.Links.Links;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Links;

public sealed class OutboundMarketplaceLinkBuilderTests
{
    private static IOutboundMarketplaceLinkBuilder Create(bool affiliateEnabled)
    {
        var destinationOptions = new AffiliateDestinationOptions();
        destinationOptions.Marketplaces["Paying"] = new AffiliateMarketplaceOptions { Slug = "paying", AffiliateEnabled = affiliateEnabled };
        destinationOptions.Marketplaces["Plain"] = new AffiliateMarketplaceOptions { Slug = "plain" };

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath);
        services.AddSingleton(Options.Create(destinationOptions));
        services.AddOutboundMarketplaceLinks();
        return services.BuildServiceProvider().GetRequiredService<IOutboundMarketplaceLinkBuilder>();
    }

    private static T WithCulture<T>(string cultureName, Func<T> action)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(cultureName);
            return action();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Affiliate_marketplace_gets_sponsored_relationship_and_label()
    {
        var link = WithCulture("en", () => Create(true).Build("paying", null, null, AffiliatePlacement.ComparisonTable));

        Assert.True(link.IsAffiliate);
        Assert.Equal("sponsored nofollow noopener", link.Rel);
        Assert.Equal("Affiliate link", link.LabelText);
    }

    [Fact]
    public void Non_affiliate_marketplace_gets_plain_relationship_and_no_label()
    {
        var link = Create(false).Build("paying", null, null, AffiliatePlacement.ComparisonTable);

        Assert.False(link.IsAffiliate);
        Assert.Equal("nofollow noopener", link.Rel);
        Assert.Null(link.LabelText);
    }

    [Fact]
    public void Unknown_marketplace_is_not_an_affiliate_link()
    {
        var link = Create(true).Build("missing", null, null, AffiliatePlacement.Tool);

        Assert.False(link.IsAffiliate);
        Assert.Equal("nofollow noopener", link.Rel);
        Assert.Null(link.LabelText);
    }

    [Fact]
    public void Danish_label_is_reklame()
    {
        var link = WithCulture("da", () => Create(true).Build("paying", null, null, AffiliatePlacement.ItemSummary));

        Assert.Equal("Reklame", link.LabelText);
    }

    [Fact]
    public void Query_parameters_follow_item_variant_placement_order()
    {
        var link = Create(false).Build("plain", "ak-47-redline", "field-tested", AffiliatePlacement.ComparisonTable);

        Assert.Equal("/go/plain/?item=ak-47-redline&variant=field-tested&placement=ComparisonTable", link.Url);
    }

    [Theory]
    [InlineData(null, null, AffiliatePlacement.MarketplaceProfile, "/go/plain/?placement=MarketplaceProfile")]
    [InlineData("item-one", null, AffiliatePlacement.FeaturedModule, "/go/plain/?item=item-one&placement=FeaturedModule")]
    [InlineData(null, "variant-one", AffiliatePlacement.Newsletter, "/go/plain/?variant=variant-one&placement=Newsletter")]
    [InlineData("item-one", "variant-one", AffiliatePlacement.Unknown, "/go/plain/?item=item-one&variant=variant-one")]
    [InlineData(null, null, AffiliatePlacement.Unknown, "/go/plain/")]
    [InlineData("", "", AffiliatePlacement.Tool, "/go/plain/?placement=Tool")]
    public void Only_set_parameters_are_written(string? item, string? variant, AffiliatePlacement placement, string expected)
    {
        Assert.Equal(expected, Create(false).Build("plain", item, variant, placement).Url);
    }

    [Fact]
    public void Slugs_are_percent_encoded()
    {
        var link = Create(false).Build("pla in/x", "a&b=c", "d e#f", AffiliatePlacement.Tool);

        Assert.Equal("/go/pla%20in%2Fx/?item=a%26b%3Dc&variant=d%20e%23f&placement=Tool", link.Url);
    }

    [Fact]
    public void Url_is_always_site_relative()
    {
        var link = Create(true).Build("paying", "https://evil.example/", "//evil.example", AffiliatePlacement.Tool);

        Assert.StartsWith("/go/paying/", link.Url, StringComparison.Ordinal);
        Assert.False(link.Url.StartsWith("//", StringComparison.Ordinal));
        Assert.DoesNotContain("://", link.Url, StringComparison.Ordinal);
        Assert.True(Uri.TryCreate(link.Url, UriKind.Relative, out _));
    }

    [Fact]
    public void Blank_marketplace_slug_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => Create(false).Build(" ", null, null, AffiliatePlacement.Tool));
    }

    [Fact]
    public void Localizer_is_resolved_from_the_Links_resource()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath);
        var localizer = services.BuildServiceProvider().GetRequiredService<IStringLocalizer<LinksResource>>();

        Assert.False(localizer["AffiliateLabel"].ResourceNotFound);
    }
}
