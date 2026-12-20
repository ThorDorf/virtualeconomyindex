using System.Net;
using Microsoft.Extensions.Logging;
using VirtualEconomyIndex.Web.Seo.CrawlerHits;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

public sealed class CrawlerHitFlusherTests
{
    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task A_verified_googlebot_request_gives_one_aggregate_and_one_crawled_page()
    {
        using var harness = new CrawlerHitHarness();
        harness.Writer.PageTypes["/cs2/items/ak-47-redline/"] = "Item";

        await harness.RequestAsync("/cs2/items/ak-47-redline/?sort=price", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress, body: "abc");
        Assert.True(await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None));

        var aggregate = Assert.Single(harness.AllAggregates);
        Assert.Equal(new DateOnly(2026, 12, 19), aggregate.HitDate);
        Assert.Equal("Googlebot", aggregate.CrawlerName);
        Assert.Equal("Item", aggregate.PageType);
        Assert.Equal(200, aggregate.StatusCode);
        Assert.Equal(1, aggregate.RequestCount);
        Assert.Equal(3, aggregate.ResponseBytes);
        var page = Assert.Single(Assert.Single(harness.Writer.AdvanceCalls));
        Assert.Equal("/cs2/items/ak-47-redline/", page.UrlPath);
        Assert.Equal(harness.Time.GetUtcNow().UtcDateTime, page.CrawledAtUtc);
    }

    [Fact]
    public async Task A_googlebot_with_a_foreign_host_name_is_unverified_and_moves_no_crawl_time()
    {
        using var harness = new CrawlerHitHarness();
        var spoofer = IPAddress.Parse("203.0.113.7");
        harness.Dns.AddCrawler(spoofer, "crawl-66-249-66-1.googlebot.com.example.net");

        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, spoofer);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.Equal(CrawlerHitFlusher.UnverifiedCrawlerName, Assert.Single(harness.AllAggregates).CrawlerName);
        Assert.Empty(harness.Writer.AdvanceCalls);
    }

    [Fact]
    public async Task A_googlebot_whose_forward_lookup_does_not_return_the_address_is_unverified()
    {
        using var harness = new CrawlerHitHarness();
        var spoofer = IPAddress.Parse("203.0.113.8");
        harness.Dns.HostNames[spoofer] = CrawlerHitHarness.GooglebotHostName;

        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, spoofer);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.Equal(CrawlerHitFlusher.UnverifiedCrawlerName, Assert.Single(harness.AllAggregates).CrawlerName);
        Assert.Empty(harness.Writer.AdvanceCalls);
        Assert.Equal(1, harness.Dns.ForwardLookupCount);
    }

    [Fact]
    public async Task A_lookup_error_is_unverified_and_not_cached()
    {
        using var harness = new CrawlerHitHarness();
        harness.Dns.FailingAddresses.Add(CrawlerHitHarness.GooglebotAddress);

        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);
        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.All(harness.AllAggregates, aggregate => Assert.Equal(CrawlerHitFlusher.UnverifiedCrawlerName, aggregate.CrawlerName));
        Assert.Equal(2, harness.Dns.ReverseLookupCount);
        Assert.Equal(0, harness.Cache.Count);
    }

    [Fact]
    public async Task An_address_inside_a_recorded_range_is_verified_and_one_outside_is_not()
    {
        using var harness = new CrawlerHitHarness();

        await harness.RequestAsync("/", CrawlerHitHarness.ClaudeBotUserAgent, IPAddress.Parse("216.73.216.40"));
        await harness.RequestAsync("/", CrawlerHitHarness.ClaudeBotUserAgent, IPAddress.Parse("198.51.100.1"));
        await harness.RequestAsync("/", CrawlerHitHarness.GptBotUserAgent, IPAddress.Parse("132.196.86.9"));
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        var byCrawler = harness.AllAggregates.ToDictionary(aggregate => aggregate.CrawlerName, aggregate => aggregate.RequestCount, StringComparer.Ordinal);
        Assert.Equal(1, byCrawler["ClaudeBot"]);
        Assert.Equal(1, byCrawler["GPTBot"]);
        Assert.Equal(1, byCrawler[CrawlerHitFlusher.UnverifiedCrawlerName]);
        Assert.Empty(harness.Writer.AdvanceCalls);
        Assert.Equal(0, harness.Dns.LookupCount);
        Assert.Single(harness.HttpClientFactory.RequestedUrls, url => url == CrawlerHitHarness.ClaudeAddressRangesUrl);
        Assert.All(harness.HttpClientFactory.RequestedClientNames, name => Assert.Equal(AddressRangeCrawlerVerification.HttpClientName, name));
    }

    [Fact]
    public async Task An_ipv6_address_inside_a_recorded_range_is_verified()
    {
        using var harness = new CrawlerHitHarness();

        await harness.RequestAsync("/", "CCBot/2.0 (https://commoncrawl.org/faq/)", IPAddress.Parse("2600:1f28:365:80aa::1"));
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.Equal("CCBot", Assert.Single(harness.AllAggregates).CrawlerName);
    }

    [Fact]
    public async Task A_failed_range_download_keeps_the_last_good_list()
    {
        using var harness = new CrawlerHitHarness();
        await harness.RequestAsync("/", CrawlerHitHarness.ClaudeBotUserAgent, IPAddress.Parse("216.73.216.40"));
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        harness.HttpClientFactory.FailingUrls.Add(CrawlerHitHarness.ClaudeAddressRangesUrl);
        harness.Time.Advance(TimeSpan.FromHours(25));
        await harness.RequestAsync("/", CrawlerHitHarness.ClaudeBotUserAgent, IPAddress.Parse("216.73.216.41"));
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.Equal(2, harness.HttpClientFactory.RequestedUrls.Count(url => url == CrawlerHitHarness.ClaudeAddressRangesUrl));
        Assert.All(harness.AllAggregates, aggregate => Assert.Equal("ClaudeBot", aggregate.CrawlerName));
        Assert.Contains(harness.Logs.Entries, entry => entry.Level == LogLevel.Warning && entry.Message.Contains("could not be downloaded", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_range_list_is_downloaded_at_most_once_per_refresh_interval()
    {
        using var harness = new CrawlerHitHarness();
        harness.HttpClientFactory.FailingUrls.Add(CrawlerHitHarness.ClaudeAddressRangesUrl);

        await harness.RequestAsync("/", CrawlerHitHarness.ClaudeBotUserAgent, IPAddress.Parse("216.73.216.40"));
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);
        harness.HttpClientFactory.FailingUrls.Clear();
        harness.Time.Advance(TimeSpan.FromHours(1));
        await harness.RequestAsync("/", CrawlerHitHarness.ClaudeBotUserAgent, IPAddress.Parse("216.73.216.40"));
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.Single(harness.HttpClientFactory.RequestedUrls);
        Assert.All(harness.AllAggregates, aggregate => Assert.Equal(CrawlerHitFlusher.UnverifiedCrawlerName, aggregate.CrawlerName));
    }

    [Fact]
    public async Task The_cache_answers_a_second_flush_without_a_lookup()
    {
        using var harness = new CrawlerHitHarness();

        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);
        var lookups = harness.Dns.LookupCount;
        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.Equal(2, lookups);
        Assert.Equal(lookups, harness.Dns.LookupCount);
        Assert.All(harness.AllAggregates, aggregate => Assert.Equal("Googlebot", aggregate.CrawlerName));
    }

    [Fact]
    public async Task A_crawler_with_method_none_is_verified_without_a_lookup()
    {
        using var harness = new CrawlerHitHarness();

        await harness.RequestAsync("/", "Open-Bot/1.0", IPAddress.Parse("192.0.2.1"));
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.Equal("Open-Bot", Assert.Single(harness.AllAggregates).CrawlerName);
        Assert.Equal(0, harness.Dns.LookupCount);
        Assert.Empty(harness.HttpClientFactory.RequestedUrls);
    }

    [Fact]
    public async Task Only_one_flush_runs_at_a_time_and_a_request_does_not_wait_for_it()
    {
        using var harness = new CrawlerHitHarness();
        harness.RecorderOptions.FlushIntervalSeconds = 60;
        harness.Writer.AddGate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await harness.RequestAsync("/a/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        Assert.Empty(harness.Writer.PageTypeRequests);
        harness.Time.Advance(TimeSpan.FromSeconds(harness.RecorderOptions.FlushIntervalSeconds));

        var request = harness.RequestAsync("/b/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await request.WaitAsync(WaitLimit);
        await harness.Writer.AddEntered.Task.WaitAsync(WaitLimit);

        Assert.False(harness.Writer.AddGate.Task.IsCompleted);
        Assert.False(await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None));
        Assert.Null(harness.Flusher.StartFlushIfDue());

        harness.Writer.AddGate.SetResult();
        var deadline = DateTime.UtcNow + WaitLimit;
        while (!await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None))
        {
            Assert.True(DateTime.UtcNow < deadline, "The background flush did not finish.");
            await Task.Delay(10);
        }

        Assert.Equal(2, Assert.Single(harness.Writer.AddCalls).Sum(aggregate => aggregate.RequestCount));
    }

    [Fact]
    public async Task No_flush_starts_before_the_interval()
    {
        using var harness = new CrawlerHitHarness();
        harness.RecorderOptions.FlushIntervalSeconds = 60;

        await harness.RequestAsync("/a/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        harness.Time.Advance(TimeSpan.FromSeconds(harness.RecorderOptions.FlushIntervalSeconds - 1));

        Assert.Null(harness.Flusher.StartFlushIfDue());
    }

    [Fact]
    public async Task A_throwing_writer_keeps_the_aggregates_for_the_next_flush()
    {
        using var harness = new CrawlerHitHarness();
        harness.Writer.AddFailuresLeft = 1;

        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);
        Assert.Empty(harness.Writer.AddCalls);
        Assert.Contains(harness.Logs.Entries, entry => entry.Level == LogLevel.Warning);

        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        var aggregate = Assert.Single(Assert.Single(harness.Writer.AddCalls));
        Assert.Equal(2, aggregate.RequestCount);
    }

    [Fact]
    public async Task The_last_flush_makes_no_lookup_and_drops_uncached_entries()
    {
        using var harness = new CrawlerHitHarness();
        var unknown = IPAddress.Parse("66.249.66.2");
        harness.Dns.AddCrawler(unknown, "crawl-66-249-66-2.googlebot.com");
        await harness.RequestAsync("/first/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);
        var lookups = harness.Dns.LookupCount;

        await harness.RequestAsync("/cached/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.RequestAsync("/uncached/", CrawlerHitHarness.GooglebotUserAgent, unknown);
        await harness.RequestAsync("/ranges/", CrawlerHitHarness.ClaudeBotUserAgent, IPAddress.Parse("216.73.216.40"));
        harness.Lifetime.StopApplication();

        Assert.Equal(lookups, harness.Dns.LookupCount);
        Assert.Empty(harness.HttpClientFactory.RequestedUrls);
        var lastCall = harness.Writer.AddCalls[^1];
        var aggregate = Assert.Single(lastCall);
        Assert.Equal("Googlebot", aggregate.CrawlerName);
        Assert.Equal(1, aggregate.RequestCount);
        var lastFlush = harness.Logs.Entries.Last(entry => entry.Values.ContainsKey("NotCheckedCount"));
        Assert.Equal(2, lastFlush.Values["NotCheckedCount"]);
    }

    [Fact]
    public async Task Paths_beyond_the_maximum_per_flush_become_other()
    {
        using var harness = new CrawlerHitHarness();
        harness.RecorderOptions.MaximumPathsPerFlush = 1;
        harness.Writer.PageTypes["/a/"] = "Item";
        harness.Writer.PageTypes["/b/"] = "Item";

        await harness.RequestAsync("/a/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.RequestAsync("/b/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.RequestAsync("/unknown/", "Open-Bot/1.0", IPAddress.Parse("192.0.2.1"));
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.Equal(["/a/"], Assert.Single(harness.Writer.PageTypeRequests));
        var pageTypes = harness.AllAggregates.Select(aggregate => (aggregate.CrawlerName, aggregate.PageType)).ToList();
        Assert.Contains(("Googlebot", "Item"), pageTypes);
        Assert.Contains(("Googlebot", CrawlerHitFlusher.OtherPageType), pageTypes);
        Assert.Contains(("Open-Bot", CrawlerHitFlusher.OtherPageType), pageTypes);
    }

    [Fact]
    public async Task Requests_on_two_dates_give_two_aggregates()
    {
        using var harness = new CrawlerHitHarness();
        harness.Time.SetUtcNow(new DateTimeOffset(2026, 12, 19, 23, 59, 59, TimeSpan.Zero));

        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        harness.Time.Advance(TimeSpan.FromSeconds(2));
        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.Equal(
            [new DateOnly(2026, 12, 19), new DateOnly(2026, 12, 20)],
            harness.AllAggregates.Select(aggregate => aggregate.HitDate).ToArray());
        Assert.Equal(new DateTime(2026, 12, 20, 0, 0, 1, DateTimeKind.Utc), Assert.Single(Assert.Single(harness.Writer.AdvanceCalls)).CrawledAtUtc);
    }

    [Fact]
    public async Task No_log_entry_contains_the_client_address_or_the_user_agent()
    {
        using var harness = new CrawlerHitHarness();
        var spoofer = IPAddress.Parse("203.0.113.77");
        harness.Dns.FailingAddresses.Add(spoofer);
        harness.Writer.AddFailuresLeft = 1;
        harness.HttpClientFactory.FailingUrls.Add(CrawlerHitHarness.GptBotAddressRangesUrl);

        await harness.RequestAsync("/?secret=1", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, spoofer);
        await harness.RequestAsync("/", CrawlerHitHarness.GptBotUserAgent, IPAddress.Parse("132.196.86.9"));
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);
        harness.Lifetime.StopApplication();

        Assert.NotEmpty(harness.Logs.Entries);
        foreach (var entry in harness.Logs.Entries)
        {
            var text = entry.AllText;
            Assert.DoesNotContain(CrawlerHitHarness.GooglebotAddress.ToString(), text, StringComparison.Ordinal);
            Assert.DoesNotContain("203.0.113.77", text, StringComparison.Ordinal);
            Assert.DoesNotContain("132.196.86.9", text, StringComparison.Ordinal);
            Assert.DoesNotContain("Mozilla", text, StringComparison.Ordinal);
            Assert.DoesNotContain("secret", text, StringComparison.Ordinal);
        }
    }
}
