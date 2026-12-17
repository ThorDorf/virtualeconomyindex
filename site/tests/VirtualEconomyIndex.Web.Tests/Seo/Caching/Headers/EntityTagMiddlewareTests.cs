using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Net.Http.Headers;
using VirtualEconomyIndex.Web.Seo.Caching.Headers;

namespace VirtualEconomyIndex.Web.Tests.Seo.Caching.Headers;

public sealed class EntityTagMiddlewareTests : IAsyncLifetime
{
    private const string HtmlContentType = "text/html; charset=utf-8";
    private const string PageBody = "<!DOCTYPE html><html><body>price 12.34</body></html>";
    private const string LastModified = "Wed, 16 Dec 2026 04:05:06 GMT";

    private static readonly byte[] LargeBody = Encoding.UTF8.GetBytes(new string('a', 2 * 1024 * 1024));

    private WebApplication? application;
    private HttpClient? client;

    private HttpClient Client => client!;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        application = builder.Build();
        application.UseMiddleware<EntityTagMiddleware>();

        application.MapGet("/page/", () => Results.Content(PageBody, HtmlContentType));
        application.MapPost("/page/", () => Results.Content(PageBody, HtmlContentType));
        application.MapGet("/chunked-page/", async (HttpContext context) =>
        {
            context.Response.ContentType = HtmlContentType;
            await context.Response.WriteAsync(PageBody[..10]);
            await context.Response.Body.FlushAsync();
            await context.Response.WriteAsync(PageBody[10..]);
        });
        application.MapGet("/modified-page/", (HttpContext context) =>
        {
            context.Response.Headers.LastModified = LastModified;
            return Results.Content(PageBody, HtmlContentType);
        });
        application.MapGet("/missing/", () => Results.Content(PageBody, HtmlContentType, statusCode: StatusCodes.Status404NotFound));
        application.MapGet("/large-page/", async (HttpContext context) =>
        {
            context.Response.ContentType = HtmlContentType;
            await context.Response.Body.WriteAsync(LargeBody);
        });
        application.MapGet("/data.json", () => Results.Text("{}", "application/json"));
        application.MapGet("/failure/", (HttpContext context) =>
        {
            context.Response.Headers.CacheControl = "public, max-age=60";
            return Results.Content("failed", HtmlContentType, statusCode: StatusCodes.Status503ServiceUnavailable);
        });

        await application.StartAsync();
        client = application.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        client?.Dispose();
        if (application is not null)
        {
            await application.DisposeAsync();
        }
    }

    private async Task<HttpResponseMessage> GetAsync(string path, Action<HttpRequestHeaders>? configure = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        configure?.Invoke(request.Headers);
        return await Client.SendAsync(request);
    }

    private static string ExpectedTag(string body) =>
        EntityTagMiddleware.CreateEntityTag(Encoding.UTF8.GetBytes(body)).ToString();

    [Fact]
    public async Task The_same_body_gives_the_same_strong_tag()
    {
        using var first = await GetAsync("/page/");
        using var second = await GetAsync("/page/");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        var tag = first.Headers.ETag;
        Assert.NotNull(tag);
        Assert.False(tag.IsWeak);
        Assert.Matches("^\"[0-9a-f]{32}\"$", tag.Tag);
        Assert.Equal(tag, second.Headers.ETag);
        Assert.Equal(ExpectedTag(PageBody), tag.Tag);
        Assert.Equal(PageBody, await first.Content.ReadAsStringAsync());
        Assert.Equal(Encoding.UTF8.GetByteCount(PageBody), first.Content.Headers.ContentLength);
    }

    [Fact]
    public async Task A_body_written_in_several_flushed_parts_gets_the_tag_of_the_whole_body()
    {
        using var response = await GetAsync("/chunked-page/");

        Assert.Equal(ExpectedTag(PageBody), response.Headers.ETag?.Tag);
        Assert.Equal(PageBody, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task An_if_none_match_hit_gives_304_with_an_empty_body_and_the_same_tag()
    {
        using var first = await GetAsync("/page/");
        var tag = first.Headers.ETag!;

        using var second = await GetAsync("/page/", headers => headers.IfNoneMatch.Add(tag));

        Assert.Equal(HttpStatusCode.NotModified, second.StatusCode);
        Assert.Empty(await second.Content.ReadAsByteArrayAsync());
        Assert.Equal(tag, second.Headers.ETag);
    }

    [Fact]
    public async Task An_if_none_match_list_containing_the_tag_gives_304()
    {
        using var response = await GetAsync("/page/", headers =>
        {
            headers.IfNoneMatch.Add(new System.Net.Http.Headers.EntityTagHeaderValue("\"0000\""));
            headers.IfNoneMatch.Add(new System.Net.Http.Headers.EntityTagHeaderValue(ExpectedTag(PageBody), isWeak: true));
        });

        Assert.Equal(HttpStatusCode.NotModified, response.StatusCode);
    }

    [Fact]
    public async Task An_if_none_match_miss_gives_the_full_page()
    {
        using var response = await GetAsync("/page/", headers =>
            headers.IfNoneMatch.Add(new System.Net.Http.Headers.EntityTagHeaderValue("\"0123456789abcdef0123456789abcdef\"")));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(PageBody, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task If_modified_since_not_earlier_than_last_modified_gives_304()
    {
        using var same = await GetAsync("/modified-page/", headers => headers.TryAddWithoutValidation(HeaderNames.IfModifiedSince, LastModified));
        using var later = await GetAsync("/modified-page/", headers => headers.TryAddWithoutValidation(HeaderNames.IfModifiedSince, "Thu, 17 Dec 2026 00:00:00 GMT"));
        using var earlier = await GetAsync("/modified-page/", headers => headers.TryAddWithoutValidation(HeaderNames.IfModifiedSince, "Wed, 16 Dec 2026 04:05:05 GMT"));

        Assert.Equal(HttpStatusCode.NotModified, same.StatusCode);
        Assert.Equal(HttpStatusCode.NotModified, later.StatusCode);
        Assert.Equal(HttpStatusCode.OK, earlier.StatusCode);
        Assert.Equal(PageBody, await earlier.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task If_modified_since_is_ignored_when_if_none_match_is_present()
    {
        using var response = await GetAsync("/modified-page/", headers =>
        {
            headers.IfNoneMatch.Add(new System.Net.Http.Headers.EntityTagHeaderValue("\"0123456789abcdef0123456789abcdef\""));
            headers.TryAddWithoutValidation(HeaderNames.IfModifiedSince, LastModified);
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task If_modified_since_without_last_modified_gives_the_full_page()
    {
        using var response = await GetAsync("/page/", headers => headers.TryAddWithoutValidation(HeaderNames.IfModifiedSince, LastModified));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task A_404_is_not_tagged()
    {
        using var response = await GetAsync("/missing/");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Null(response.Headers.ETag);
        Assert.Equal(PageBody, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_two_megabyte_body_streams_through_untouched()
    {
        using var response = await GetAsync("/large-page/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null(response.Headers.ETag);
        Assert.Equal(LargeBody, await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task A_response_that_is_not_html_is_not_tagged()
    {
        using var response = await GetAsync("/data.json");

        Assert.Null(response.Headers.ETag);
        Assert.Equal("{}", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_post_is_not_tagged()
    {
        using var response = await Client.PostAsync("/page/", null);

        Assert.Null(response.Headers.ETag);
        Assert.Equal(PageBody, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_response_with_status_500_or_above_gets_no_store()
    {
        using var response = await GetAsync("/failure/");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("no-store", response.Headers.CacheControl?.ToString());
        Assert.Null(response.Headers.ETag);
    }
}
