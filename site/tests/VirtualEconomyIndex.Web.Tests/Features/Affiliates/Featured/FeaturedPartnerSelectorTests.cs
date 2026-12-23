using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Features.Affiliates.Featured;

namespace VirtualEconomyIndex.Web.Tests.Features.Affiliates.Featured;

public sealed class FeaturedPartnerSelectorTests
{
    private static readonly DateOnly StartsOn = new(2027, 1, 10);
    private static readonly DateOnly EndsOn = new(2027, 1, 20);

    private static readonly string[] Slugs = ["alpha", "beta", "gamma"];

    private static FeaturedPartnerSelector Create(DateTime nowUtc, bool enabled, params string[] slugs)
    {
        var options = new FeaturedMarketplaceOptions { Enabled = enabled };
        options.Partners.AddRange(slugs.Select(slug => new FeaturedPartnerOptions { MarketplaceSlug = slug, StartsOn = StartsOn, EndsOn = EndsOn }));
        return new FeaturedPartnerSelector(Options.Create(options), new FakeTimeProvider(new DateTimeOffset(nowUtc, TimeSpan.Zero)));
    }

    [Fact]
    public void Every_partner_gets_an_equal_share_of_the_variants_and_of_the_days()
    {
        var noon = new DateTime(2027, 1, 12, 12, 0, 0);
        var today = Create(noon, true, Slugs);

        var byVariant = Enumerable.Range(1, 300).Select(variant => today.Select(variant)!.MarketplaceSlug).ToList();
        var byDay = Enumerable.Range(0, 3).Select(day => Create(noon.AddDays(day), true, Slugs).Select(7)!.MarketplaceSlug).ToList();

        Assert.All(byVariant.CountBy(slug => slug), share => Assert.Equal(100, share.Value));
        Assert.Equal(Slugs, byDay.Order());
        Assert.Equal(Slugs[(new DateOnly(2027, 1, 12).DayNumber + 7) % 3], today.Select(7)!.MarketplaceSlug);
        Assert.Equal(Slugs, today.GetActivePartners().Select(partner => partner.MarketplaceSlug).Order());
    }

    [Theory]
    [InlineData("2027-01-09T23:59:59", false)]
    [InlineData("2027-01-10T00:00:00", true)]
    [InlineData("2027-01-20T23:59:59", true)]
    [InlineData("2027-01-21T00:00:00", false)]
    public void A_partner_is_active_from_its_first_to_its_last_day(string nowUtc, bool expected)
    {
        var selector = Create(DateTime.Parse(nowUtc, System.Globalization.CultureInfo.InvariantCulture), true, "alpha");

        Assert.Equal(expected, selector.Select(1) is not null);
        Assert.Equal(expected, new FeaturedPartnerSource(selector).IsFeaturedPartner("alpha"));
        Assert.False(new FeaturedPartnerSource(selector).IsFeaturedPartner("beta"));
    }

    [Fact]
    public void Nothing_is_active_when_the_feature_is_off()
    {
        var selector = Create(new DateTime(2027, 1, 12), false, "alpha");

        Assert.Null(selector.Select(1));
        Assert.Empty(selector.GetActivePartners());
    }
}
