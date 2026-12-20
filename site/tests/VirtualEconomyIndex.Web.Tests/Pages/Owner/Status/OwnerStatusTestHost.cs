using System.Net;
using System.Net.Http.Headers;
using AngleSharp;
using AngleSharp.Dom;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Pages.Owner.Status;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Owner.Status;

/// <summary>
/// The Web host with an owner key and, unless a connection string is given, a fake <see cref="IOwnerStatusReader"/>.
/// Cookies are handled by hand: <see cref="CreateClient"/> does not store them.
/// </summary>
internal sealed class OwnerStatusTestHost : IDisposable
{
    public const string OwnerKey = "owner-status-test-key-0123456789";

    public const string Path = "/owner/status/";

    private const string AntiforgeryFieldName = "__RequestVerificationToken";

    private readonly HostingWebApplicationFactory baseFactory;

    public OwnerStatusTestHost(
        string? ownerKey = OwnerKey,
        IOwnerStatusReader? reader = null,
        string? connectionString = null,
        TimeProvider? timeProvider = null,
        int signInPermitLimit = 10)
    {
        baseFactory = new HostingWebApplicationFactory(connectionString, new Dictionary<string, string?>
        {
            ["Owner:Key"] = ownerKey,
            ["RateLimiting:SignIn:PermitLimit"] = signInPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
        });
        Factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            if (reader is not null)
            {
                services.AddScoped(_ => reader);
            }

            if (timeProvider is not null)
            {
                services.AddSingleton(timeProvider);
            }
        }));
    }

    public WebApplicationFactory<Program> Factory { get; }

    public HttpClient CreateClient() => Factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = false, AllowAutoRedirect = false });

    /// <summary>Gets the page and returns the anti-forgery token and the cookie header value that goes with it.</summary>
    public static async Task<(string Token, string CookieHeader)> GetFormTokenAsync(HttpClient client)
    {
        using var response = await client.GetAsync(new Uri(Path, UriKind.Relative));
        var document = await ParseAsync(response);
        var token = document.QuerySelector($"input[name='{AntiforgeryFieldName}']")?.GetAttribute("value")
            ?? throw new InvalidOperationException("The form has no anti-forgery token.");
        return (token, string.Join("; ", SetCookieValues(response).Select(setCookie => setCookie.Split(';')[0])));
    }

    public static async Task<HttpResponseMessage> PostKeyAsync(HttpClient client, string key)
    {
        var (token, cookieHeader) = await GetFormTokenAsync(client);
        return await PostKeyAsync(client, key, token, cookieHeader);
    }

    public static async Task<HttpResponseMessage> PostKeyAsync(HttpClient client, string key, string? token, string cookieHeader)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Path, UriKind.Relative));
        var fields = new List<KeyValuePair<string, string>> { new("key", key) };
        if (token is not null)
        {
            fields.Add(new KeyValuePair<string, string>(AntiforgeryFieldName, token));
        }

        request.Content = new FormUrlEncodedContent(fields);
        request.Headers.Add("Cookie", cookieHeader);
        return await client.SendAsync(request);
    }

    public static async Task<HttpResponseMessage> GetWithCookieAsync(HttpClient client, string cookieHeader)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(Path, UriKind.Relative));
        request.Headers.Add("Cookie", cookieHeader);
        return await client.SendAsync(request);
    }

    public static IReadOnlyList<string> SetCookieValues(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var values) ? values.ToList() : [];

    public static async Task<IDocument> ParseAsync(HttpResponseMessage response)
    {
        var html = await response.Content.ReadAsStringAsync();
        return await BrowsingContext.New(Configuration.Default).OpenAsync(request => request.Content(html));
    }

    /// <summary>Signs in with the right key and returns the cookie header of the new <c>owner-key</c> cookie.</summary>
    public static async Task<string> SignInAsync(HttpClient client)
    {
        using var response = await PostKeyAsync(client, OwnerKey);
        Assert.Equal(HttpStatusCode.SeeOther, response.StatusCode);
        var ownerCookie = SetCookieValues(response).Single(setCookie => setCookie.StartsWith("owner-key=", StringComparison.Ordinal));
        return ownerCookie.Split(';')[0];
    }

    public void Dispose()
    {
        Factory.Dispose();
        baseFactory.Dispose();
    }

    public static MediaTypeHeaderValue? ContentType(HttpResponseMessage response) => response.Content.Headers.ContentType;
}
