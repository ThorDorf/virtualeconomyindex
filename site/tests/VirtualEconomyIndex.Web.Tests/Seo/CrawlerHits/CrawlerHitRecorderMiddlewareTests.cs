using System.Net;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Seo.CrawlerHits;

namespace VirtualEconomyIndex.Web.Tests.Seo.CrawlerHits;

public sealed class CrawlerHitRecorderMiddlewareTests
{
    [Fact]
    public async Task A_crawler_request_queues_one_entry_with_path_status_bytes_and_address()
    {
        using var harness = new CrawlerHitHarness();

        await harness.RequestAsync("/cs2/items/ak-47-redline/?sort=price", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress, body: "12345");

        var entry = Assert.Single(harness.Queue.Drain());
        Assert.Equal("Googlebot", entry.CrawlerName);
        Assert.Equal("/cs2/items/ak-47-redline/", entry.Path);
        Assert.Equal(200, entry.StatusCode);
        Assert.Equal(5, entry.ResponseBytes);
        Assert.Equal(CrawlerHitHarness.GooglebotAddress, entry.ClientAddress);
        Assert.Equal(harness.Time.GetUtcNow().UtcDateTime, entry.RequestedAtUtc);
    }

    [Fact]
    public async Task A_browser_request_records_nothing()
    {
        using var harness = new CrawlerHitHarness();

        await harness.RequestAsync("/", CrawlerHitHarness.BrowserUserAgent, IPAddress.Parse("192.0.2.10"));

        Assert.Empty(harness.Queue.Drain());
    }

    [Theory]
    [InlineData(StatusCodes.Status304NotModified)]
    [InlineData(StatusCodes.Status404NotFound)]
    [InlineData(StatusCodes.Status301MovedPermanently)]
    public async Task Answers_without_a_page_are_recorded_with_their_status_code(int statusCode)
    {
        using var harness = new CrawlerHitHarness();

        await harness.RequestAsync("/old/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress, statusCode, body: string.Empty);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        var aggregate = Assert.Single(harness.AllAggregates);
        Assert.Equal(statusCode, aggregate.StatusCode);
        Assert.Equal(0, aggregate.ResponseBytes);
    }

    [Fact]
    public async Task A_throwing_pipeline_is_recorded_as_500_and_the_exception_is_rethrown()
    {
        using var harness = new CrawlerHitHarness();
        var middleware = harness.CreateMiddleware(_ => throw new InvalidOperationException("Broken page."));
        var context = CrawlerHitHarness.CreateContext("/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        var originalBody = context.Response.Body;

        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context));

        Assert.Equal(500, Assert.Single(harness.Queue.Drain()).StatusCode);
        Assert.Same(originalBody, context.Response.Body);
    }

    [Fact]
    public async Task The_response_body_status_and_headers_are_unchanged_byte_for_byte()
    {
        using var harness = new CrawlerHitHarness();
        RequestDelegate handler = async context =>
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = "text/html; charset=utf-8";
            context.Response.Headers[HeaderNames.CacheControl] = "public, max-age=300";
            context.Response.Headers[HeaderNames.ETag] = "\"abc\"";
            await context.Response.Body.WriteAsync(Encoding.UTF8.GetBytes("<!DOCTYPE html><p>Prix ✓</p>"));
            context.Response.Body.WriteByte((byte)'\n');
            context.Response.Body.Write(Encoding.UTF8.GetBytes("end"), 0, 3);
            await context.Response.Body.FlushAsync();
        };

        var direct = CrawlerHitHarness.CreateContext("/cs2/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await handler(direct);
        var recorded = CrawlerHitHarness.CreateContext("/cs2/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        var originalBody = recorded.Response.Body;
        await harness.CreateMiddleware(handler).InvokeAsync(recorded);

        Assert.Same(originalBody, recorded.Response.Body);
        Assert.Equal(((MemoryStream)direct.Response.Body).ToArray(), ((MemoryStream)recorded.Response.Body).ToArray());
        Assert.Equal(direct.Response.StatusCode, recorded.Response.StatusCode);
        Assert.Equal(
            direct.Response.Headers.OrderBy(header => header.Key, StringComparer.Ordinal).Select(header => $"{header.Key}: {header.Value}"),
            recorded.Response.Headers.OrderBy(header => header.Key, StringComparer.Ordinal).Select(header => $"{header.Key}: {header.Value}"));
        Assert.False(recorded.Response.Headers.ContainsKey(HeaderNames.SetCookie));
        Assert.Equal(((MemoryStream)direct.Response.Body).Length, Assert.Single(harness.Queue.Drain()).ResponseBytes);
    }

    [Fact]
    public async Task A_full_queue_drops_the_entry_and_counts_it()
    {
        using var harness = new CrawlerHitHarness();
        harness.RecorderOptions.QueueCapacity = 1;

        await harness.RequestAsync("/a/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.RequestAsync("/b/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress);
        await harness.Flusher.FlushAsync(allowLookups: true, CancellationToken.None);

        Assert.Equal(1, Assert.Single(harness.AllAggregates).RequestCount);
        var flushEntry = Assert.Single(harness.Logs.Entries, entry => entry.Values.ContainsKey("DroppedCount"));
        Assert.Equal(1L, flushEntry.Values["DroppedCount"]);
    }

    [Fact]
    public async Task An_ipv4_address_mapped_to_ipv6_is_recorded_as_ipv4()
    {
        using var harness = new CrawlerHitHarness();

        await harness.RequestAsync("/", CrawlerHitHarness.GooglebotUserAgent, CrawlerHitHarness.GooglebotAddress.MapToIPv6());

        Assert.Equal(CrawlerHitHarness.GooglebotAddress, Assert.Single(harness.Queue.Drain()).ClientAddress);
    }

    [Fact]
    public void The_registration_has_order_55()
    {
        Assert.Equal(55, new CrawlerHitRecorderMiddlewareRegistration().Order);
    }
}
