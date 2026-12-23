using System.Net;
using System.Text;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Account.Watchlist;

/// <summary><c>/account/watchlist/</c> and the stars that lead to it, against the sample database.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class WatchlistIntegrationTests(DatabaseFixture fixture)
{
    private const string PagePath = "/account/watchlist/";

    [Fact]
    public async Task The_page_is_empty_private_and_not_indexed()
    {
        await WithClientAsync(async client =>
        {
            using var response = await client.GetAsync(new Uri(PagePath, UriKind.Relative));
            var html = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("no-store", response.Headers.CacheControl!.ToString(), StringComparison.Ordinal);
            Assert.False(response.Headers.Contains("Set-Cookie"));
            Assert.Contains("noindex, nofollow", html, StringComparison.Ordinal);
            Assert.Contains("data-watchlist-page", html, StringComparison.Ordinal);
            Assert.Contains("<noscript>", html, StringComparison.Ordinal);
            Assert.Contains("stage-pair", html, StringComparison.Ordinal);
        });
    }

    [Fact]
    public async Task A_posted_list_comes_back_with_prices()
    {
        await WithClientAsync(async client =>
        {
            using var response = await PostAsync(client, """
                {"version":1,"entries":[
                    {"path":"/cs2/items/ak-47-redline/","addedAt":"2026-12-20T10:00:00.000Z"},
                    {"path":"/cs2/items/ak-47-redline/","addedAt":"2026-12-21T10:00:00.000Z"},
                    {"path":"/cs2/cases/kilowatt-case/","addedAt":"2026-12-20T10:00:00.000Z"},
                    {"path":"/cs2/items/ak-47-redline/stattrak-field-tested/","addedAt":"2031-01-01T10:00:00.000Z"},
                    {"path":"/cs2/items/no-such-item/","addedAt":"2026-12-20T10:00:00.000Z"},
                    {"path":"<script>","addedAt":"2026-12-20T10:00:00.000Z"}]}
                """);
            var html = await response.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Contains("no-store", response.Headers.CacheControl!.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("<html", html, StringComparison.Ordinal);
            Assert.Equal(1, html.Split("data-stage ").Length - 1);
            Assert.Equal(2, html.Split("data-watch-card=").Length - 1);
            Assert.Contains("20 Dec", html, StringComparison.Ordinal);
            Assert.Contains("Added today", html, StringComparison.Ordinal);
            Assert.Contains("<span>No such item</span>", html, StringComparison.Ordinal);
            Assert.Contains("data-text-watching=\"Remove\"", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<script", html, StringComparison.Ordinal);
        });
    }

    [Theory]
    [InlineData("")]
    [InlineData("nonsense")]
    [InlineData("{\"version\":1}")]
    [InlineData("{\"version\":1,\"entries\":[{\"path\":\"/cs2/items/a/\",\"addedAt\":\"yesterday\"}]}")]
    public async Task A_list_that_cannot_be_read_is_refused(string body)
    {
        await WithClientAsync(async client =>
        {
            using var response = await PostAsync(client, body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        });
    }

    [Theory]
    [InlineData("/cs2/items/ak-47-redline/", "/cs2/items/ak-47-redline/")]
    [InlineData("/cs2/items/ak-47-redline/?variant=field-tested", "/cs2/items/ak-47-redline/")]
    [InlineData("/cs2/items/ak-47-redline/?variant=stattrak-field-tested", "/cs2/items/ak-47-redline/stattrak-field-tested/")]
    [InlineData("/cs2/cases/kilowatt-case/", "/cs2/cases/kilowatt-case/")]
    public async Task The_star_of_a_page_watches_the_version_it_shows(string address, string watched)
    {
        await WithClientAsync(async client =>
        {
            var html = await client.GetStringAsync(new Uri(address, UriKind.Relative));

            Assert.Contains($"data-watch=\"{watched}\"", html, StringComparison.Ordinal);
            Assert.Contains($"class=\"watchlist-link\" href=\"{PagePath}\"", html, StringComparison.Ordinal);
        });
    }

    private static Task<HttpResponseMessage> PostAsync(HttpClient client, string body) =>
        client.PostAsync(new Uri(PagePath, UriKind.Relative), new StringContent(body, Encoding.UTF8, "application/json"));

    private async Task WithClientAsync(Func<HttpClient, Task> test)
    {
        using var baseFactory = new HostingWebApplicationFactory(fixture.ConnectionString, new Dictionary<string, string?>());
        using var factory = baseFactory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
            services.AddSingleton<TimeProvider>(new FakeTimeProvider(new DateTimeOffset(DatabaseFixture.SampleNowUtc)))));
        using var client = factory.CreateClient();
        await test(client);
    }
}
