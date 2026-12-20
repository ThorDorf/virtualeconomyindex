using System.Net;
using VirtualEconomyIndex.Web.Seo.CrawlerHits;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

public sealed class CrawlerVerificationTests
{
    [Theory]
    [InlineData("crawl-66-249-66-1.googlebot.com", ".googlebot.com", true)]
    [InlineData("crawl-66-249-66-1.GOOGLEBOT.com", ".googlebot.com", true)]
    [InlineData("rate-limited-proxy-1.google.com", "google.com", true)]
    [InlineData("evilgooglebot.com", ".googlebot.com", false)]
    [InlineData("evilgooglebot.com", "googlebot.com", false)]
    [InlineData("googlebot.com.example.net", ".googlebot.com", false)]
    [InlineData("crawl.googlebot.com", "", false)]
    public void A_suffix_matches_only_on_a_label_boundary(string hostName, string suffix, bool expected)
    {
        Assert.Equal(expected, ReverseDnsCrawlerVerification.EndsWithSuffix(hostName, suffix));
    }

    [Fact]
    public async Task A_host_name_with_a_trailing_dot_is_verified()
    {
        using var harness = new CrawlerHitHarness();
        var address = IPAddress.Parse("40.77.167.1");
        harness.Dns.HostNames[address] = "crawl-66-249-66-1.googlebot.com.";
        harness.Dns.Addresses["crawl-66-249-66-1.googlebot.com"] = [address];

        var result = await harness.CreateVerifier().VerifyAsync("Googlebot", address, allowLookups: true, CancellationToken.None);

        Assert.Equal(CrawlerVerificationResult.Verified, result);
    }

    [Fact]
    public async Task An_address_without_a_host_name_fails()
    {
        using var harness = new CrawlerHitHarness();

        var result = await harness.CreateVerifier().VerifyAsync("Googlebot", IPAddress.Parse("192.0.2.200"), allowLookups: true, CancellationToken.None);

        Assert.Equal(CrawlerVerificationResult.Failed, result);
        Assert.Equal(0, harness.Dns.ForwardLookupCount);
    }

    [Fact]
    public async Task An_unknown_crawler_name_fails()
    {
        using var harness = new CrawlerHitHarness();

        var result = await harness.CreateVerifier().VerifyAsync("Unknown", CrawlerHitHarness.GooglebotAddress, allowLookups: true, CancellationToken.None);

        Assert.Equal(CrawlerVerificationResult.Failed, result);
    }

    [Fact]
    public async Task Without_lookups_an_uncached_pair_is_not_checked()
    {
        using var harness = new CrawlerHitHarness();

        var result = await harness.CreateVerifier().VerifyAsync("Googlebot", CrawlerHitHarness.GooglebotAddress, allowLookups: false, CancellationToken.None);

        Assert.Equal(CrawlerVerificationResult.NotChecked, result);
        Assert.Equal(0, harness.Dns.LookupCount);
    }

    [Fact]
    public void The_recorded_vendor_files_parse()
    {
        foreach (var fileName in new[]
        {
            "ClaudeBot-address-ranges-2026-12-19.json",
            "GPTBot-address-ranges-2026-12-19.json",
            "CCBot-address-ranges-2026-12-19.json",
        })
        {
            var networks = AddressRangeCrawlerVerification.Parse(FakeAddressRangesHttpClientFactory.ReadFixture(fileName));
            Assert.NotNull(networks);
            Assert.Equal(3, networks.Count);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{\"items\": []}")]
    [InlineData("{\"prefixes\": []}")]
    [InlineData("{\"prefixes\": [{\"ipv4Prefix\": \"not an address\"}]}")]
    [InlineData("{\"prefixes\": [{\"cidr\": \"192.0.2.0/24\"}]}")]
    public void A_list_in_another_format_is_rejected(string json)
    {
        Assert.Null(AddressRangeCrawlerVerification.Parse(json));
    }
}
