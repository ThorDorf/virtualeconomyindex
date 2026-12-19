using System.Net;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Seo.CrawlerHits;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

public sealed class CrawlerVerificationCacheTests
{
    private static readonly IPAddress First = IPAddress.Parse("192.0.2.1");
    private static readonly IPAddress Second = IPAddress.Parse("192.0.2.2");
    private static readonly IPAddress Third = IPAddress.Parse("2001:db8::3");

    [Fact]
    public void A_result_is_kept_for_the_configured_minutes()
    {
        var time = new FakeTimeProvider();
        var cache = new CrawlerVerificationCache(Options.Create(new CrawlerHitRecorderOptions { VerificationCacheMinutes = 10 }), time);

        cache.Set("Googlebot", First, CrawlerVerificationResult.Verified);
        time.Advance(TimeSpan.FromMinutes(9));
        Assert.True(cache.TryGet("Googlebot", First, out var result));
        Assert.Equal(CrawlerVerificationResult.Verified, result);

        time.Advance(TimeSpan.FromMinutes(1));
        Assert.False(cache.TryGet("Googlebot", First, out _));
        Assert.Equal(0, cache.Count);
    }

    [Fact]
    public void The_key_is_the_crawler_name_and_the_address()
    {
        var cache = new CrawlerVerificationCache(Options.Create(new CrawlerHitRecorderOptions()), new FakeTimeProvider());

        cache.Set("Googlebot", First, CrawlerVerificationResult.Failed);

        Assert.False(cache.TryGet("Bingbot", First, out _));
        Assert.False(cache.TryGet("Googlebot", Second, out _));
        Assert.True(cache.TryGet("Googlebot", First, out var result));
        Assert.Equal(CrawlerVerificationResult.Failed, result);
    }

    [Fact]
    public void The_oldest_entry_is_evicted_at_the_limit()
    {
        var time = new FakeTimeProvider();
        var cache = new CrawlerVerificationCache(Options.Create(new CrawlerHitRecorderOptions { MaximumCachedAddresses = 2 }), time);

        cache.Set("Googlebot", First, CrawlerVerificationResult.Verified);
        time.Advance(TimeSpan.FromSeconds(1));
        cache.Set("Googlebot", Second, CrawlerVerificationResult.Verified);
        time.Advance(TimeSpan.FromSeconds(1));
        cache.Set("Googlebot", Third, CrawlerVerificationResult.Verified);

        Assert.Equal(2, cache.Count);
        Assert.False(cache.TryGet("Googlebot", First, out _));
        Assert.True(cache.TryGet("Googlebot", Second, out _));
        Assert.True(cache.TryGet("Googlebot", Third, out _));
    }

    [Fact]
    public async Task An_evicted_pair_is_looked_up_again()
    {
        using var harness = new CrawlerHitHarness();
        harness.RecorderOptions.MaximumCachedAddresses = 1;
        var other = IPAddress.Parse("66.249.66.9");
        harness.Dns.AddCrawler(other, "crawl-66-249-66-9.googlebot.com");
        var verifier = harness.CreateVerifier();

        await verifier.VerifyAsync("Googlebot", CrawlerHitHarness.GooglebotAddress, allowLookups: true, CancellationToken.None);
        await verifier.VerifyAsync("Googlebot", other, allowLookups: true, CancellationToken.None);
        var lookups = harness.Dns.LookupCount;
        Assert.Equal(CrawlerVerificationResult.Verified, await verifier.VerifyAsync("Googlebot", CrawlerHitHarness.GooglebotAddress, allowLookups: true, CancellationToken.None));

        Assert.Equal(lookups + 2, harness.Dns.LookupCount);
    }
}
