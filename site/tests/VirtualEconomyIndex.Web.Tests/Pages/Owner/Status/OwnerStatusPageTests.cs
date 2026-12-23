using System.Net;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Web.Pages.Owner.Status;

namespace VirtualEconomyIndex.Web.Tests.Pages.Owner.Status;

/// <summary>The sign-in, headers and tables of <c>/owner/status/</c> with a fake reader (no database).</summary>
public sealed class OwnerStatusPageTests
{
    private static readonly DateTime ReadAtUtc = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static FakeOwnerStatusReader CreateReader() => new(FakeOwnerStatusReader.CreateReport(ReadAtUtc));

    private static FakeTimeProvider CreateClock() => new(new DateTimeOffset(ReadAtUtc));

    [Fact]
    public async Task With_no_key_configured_the_page_is_404_and_never_read()
    {
        const string ownerKey = "";
        var reader = CreateReader();
        using var host = new OwnerStatusTestHost(ownerKey, reader);
        using var client = host.CreateClient();

        using var getResponse = await client.GetAsync(new Uri(OwnerStatusTestHost.Path, UriKind.Relative));
        using var postResponse = await client.PostAsync(new Uri(OwnerStatusTestHost.Path, UriKind.Relative), new FormUrlEncodedContent([new("key", "anything")]));

        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, postResponse.StatusCode);
        Assert.Equal(0, reader.CallCount);
        AssertPrivateAndNotIndexable(getResponse);
    }

    [Fact]
    public async Task Without_a_cookie_the_page_shows_one_password_field_and_no_data()
    {
        var reader = CreateReader();
        using var host = new OwnerStatusTestHost(reader: reader, timeProvider: CreateClock());
        using var client = host.CreateClient();

        using var response = await client.GetAsync(new Uri(OwnerStatusTestHost.Path, UriKind.Relative));
        var document = await OwnerStatusTestHost.ParseAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(document.QuerySelectorAll("input[type='password']"));
        Assert.Empty(document.QuerySelectorAll("table"));
        Assert.Equal(0, reader.CallCount);
        AssertPrivateAndNotIndexable(response);
    }

    [Fact]
    public async Task A_wrong_key_gives_the_form_again_without_a_cookie()
    {
        var reader = CreateReader();
        using var host = new OwnerStatusTestHost(reader: reader, timeProvider: CreateClock());
        using var client = host.CreateClient();

        using var response = await OwnerStatusTestHost.PostKeyAsync(client, "wrong-key");
        var document = await OwnerStatusTestHost.ParseAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(document.QuerySelectorAll("input[type='password']"));
        Assert.NotNull(document.QuerySelector("[role='alert']"));
        Assert.DoesNotContain(OwnerStatusTestHost.SetCookieValues(response), setCookie => setCookie.StartsWith("owner-key=", StringComparison.Ordinal));
        Assert.Equal(0, reader.CallCount);
        AssertPrivateAndNotIndexable(response);
    }

    [Fact]
    public async Task The_right_key_sets_the_cookie_redirects_with_303_and_shows_the_tables()
    {
        var reader = CreateReader();
        using var host = new OwnerStatusTestHost(reader: reader, timeProvider: CreateClock());
        using var client = host.CreateClient();

        using var signInResponse = await OwnerStatusTestHost.PostKeyAsync(client, OwnerStatusTestHost.OwnerKey);
        var cookie = OwnerStatusTestHost.SetCookieValues(signInResponse).Single(setCookie => setCookie.StartsWith("owner-key=", StringComparison.Ordinal));
        using var pageResponse = await OwnerStatusTestHost.GetWithCookieAsync(client, cookie.Split(';')[0]);
        var document = await OwnerStatusTestHost.ParseAsync(pageResponse);

        Assert.Equal(HttpStatusCode.SeeOther, signInResponse.StatusCode);
        Assert.Equal(OwnerStatusTestHost.Path, signInResponse.Headers.Location?.OriginalString);
        Assert.StartsWith("owner-key=" + OwnerKeyCookie.CreateValue(OwnerStatusTestHost.OwnerKey), cookie, StringComparison.Ordinal);
        Assert.DoesNotContain(OwnerStatusTestHost.OwnerKey, cookie, StringComparison.Ordinal);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/owner", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("max-age=2592000", cookie, StringComparison.OrdinalIgnoreCase);
        AssertPrivateAndNotIndexable(signInResponse);

        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        Assert.Empty(document.QuerySelectorAll("input[type='password']"));
        Assert.Equal(1, reader.CallCount);
        Assert.Equal(11, document.QuerySelectorAll("section h2").Length);
        AssertPrivateAndNotIndexable(pageResponse);
        var text = document.Body!.TextContent;
        Assert.Contains("FakeFailingJob", text, StringComparison.Ordinal);
        Assert.Contains("FakeConnector", text, StringComparison.Ordinal);
        Assert.Contains("Fake Marketplace", text, StringComparison.Ordinal);
        Assert.Contains("fake log message", text, StringComparison.Ordinal);
        Assert.Contains("fake job error", text, StringComparison.Ordinal);
        Assert.Contains("fake_table", text, StringComparison.Ordinal);
        Assert.Contains("8.4.0-fake", text, StringComparison.Ordinal);
        Assert.Contains("2027-01-01 12:00:00 UTC", text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_forged_cookie_is_refused()
    {
        const string cookieHeader = "forged";
        var reader = CreateReader();
        using var host = new OwnerStatusTestHost(reader: reader, timeProvider: CreateClock());
        using var client = host.CreateClient();
        var forged = cookieHeader.StartsWith("owner-key=", StringComparison.Ordinal) ? cookieHeader : "owner-key=" + cookieHeader;

        using var response = await OwnerStatusTestHost.GetWithCookieAsync(client, forged);
        var document = await OwnerStatusTestHost.ParseAsync(response);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Single(document.QuerySelectorAll("input[type='password']"));
        Assert.Empty(document.QuerySelectorAll("table"));
        Assert.Equal(0, reader.CallCount);
    }

    [Fact]
    public async Task The_raw_key_and_a_cookie_made_with_another_key_are_not_accepted_as_cookies()
    {
        var reader = CreateReader();
        using var host = new OwnerStatusTestHost(reader: reader, timeProvider: CreateClock());
        using var client = host.CreateClient();

        using var rawKeyResponse = await OwnerStatusTestHost.GetWithCookieAsync(client, "owner-key=" + OwnerStatusTestHost.OwnerKey);
        using var otherKeyResponse = await OwnerStatusTestHost.GetWithCookieAsync(client, "owner-key=" + OwnerKeyCookie.CreateValue("another-key"));

        Assert.Empty((await OwnerStatusTestHost.ParseAsync(rawKeyResponse)).QuerySelectorAll("table"));
        Assert.Empty((await OwnerStatusTestHost.ParseAsync(otherKeyResponse)).QuerySelectorAll("table"));
        Assert.Equal(0, reader.CallCount);
    }

    private static void AssertPrivateAndNotIndexable(HttpResponseMessage response)
    {
        var cacheControl = response.Headers.CacheControl;
        Assert.NotNull(cacheControl);
        Assert.True(cacheControl.Private);
        Assert.True(cacheControl.NoStore);
        Assert.False(cacheControl.Public);
        Assert.Equal("noindex, nofollow", string.Join(", ", response.Headers.GetValues("X-Robots-Tag")));
    }
}
