using System.Globalization;
using System.Net;
using System.Text.Json;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Testing;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.Pages.Support;

namespace VirtualEconomyIndex.Web.Tests.Pages.Company.FreeData;

/// <summary>The data interface and its documentation through the whole site: middleware, cache, limit and database.</summary>
[Collection(DatabaseCollection.Name)]
[Trait("Category", "Integration")]
public sealed class FreeDataIntegrationTests(DatabaseFixture fixture)
{
    private const string Item = "/api/v1/games/cs2/items/ak-47-redline";
    private const string History = Item + "/variants/field-tested/history";
    private const string IndexValues = "/api/v1/indexes/cs2-100/values";

    [Fact]
    public async Task Figures_come_back_in_the_envelope_and_any_site_may_read_them()
    {
        using var host = CreateHost();
        using var client = CreateClient(host);

        using var response = await client.GetAsync(new Uri(Item, UriKind.Relative));
        using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("*", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Equal("noindex", Assert.Single(response.Headers.GetValues("X-Robots-Tag")));
        Assert.True(response.Headers.CacheControl!.Public);
        Assert.False(response.Headers.Contains("Set-Cookie"));
        Assert.Equal("Data: virtualeconomyindex.com", answer.RootElement.GetProperty("meta").GetProperty("attribution").GetString());
        var data = answer.RootElement.GetProperty("data");
        Assert.Equal("https://virtualeconomyindex.com/cs2/items/ak-47-redline/", data.GetProperty("pageAddress").GetString());
        Assert.Contains(data.GetProperty("variants").EnumerateArray(), variant =>
            variant.GetProperty("referencePrice") is { ValueKind: JsonValueKind.Object } price && price.GetProperty("amount").GetDecimal() > 0m);
    }

    [Theory]
    [InlineData(History)]
    [InlineData(IndexValues)]
    public async Task The_chosen_days_decide_the_answer_also_when_another_answer_is_cached(string path)
    {
        using var host = CreateHost();
        using var client = CreateClient(host);

        var all = await ReadDatesAsync(client, path);
        var chosen = await ReadDatesAsync(client, path + "?from=2026-12-28&to=2026-12-30");
        var again = await ReadDatesAsync(client, path + "?from=2026-12-29&to=2026-12-30");

        Assert.True(all.Count > chosen.Count);
        Assert.Equal(["2026-12-28", "2026-12-29", "2026-12-30"], chosen);
        Assert.Equal(["2026-12-29", "2026-12-30"], again);
        Assert.DoesNotContain("2027-01-01", all);
    }

    [Theory]
    [InlineData("?to=2020-01-01")]
    [InlineData("?from=2027-01-01")]
    [InlineData("?from=2020-01-01&to=2020-01-07")]
    public async Task Days_without_closes_give_an_empty_list(string days)
    {
        using var host = CreateHost();
        using var client = CreateClient(host);

        Assert.Empty(await ReadDatesAsync(client, IndexValues + days));
        Assert.Empty(await ReadDatesAsync(client, History + days));
    }

    [Fact]
    public async Task Only_prices_name_a_currency_and_no_change_gives_an_earlier_price_away()
    {
        using var host = CreateHost();
        using var client = CreateClient(host);

        var item = await client.GetStringAsync(new Uri(Item, UriKind.Relative));
        var indexes = await client.GetStringAsync(new Uri("/api/v1/indexes", UriKind.Relative));

        Assert.Contains("\"currencyCode\":\"USD\"", item, StringComparison.Ordinal);
        Assert.DoesNotContain("changePercent", item, StringComparison.Ordinal);
        Assert.Contains("cs2-100", indexes, StringComparison.Ordinal);
        Assert.DoesNotContain("currencyCode", indexes, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Without_the_database_the_answer_is_still_one_a_program_can_read()
    {
        using var host = new HostingWebApplicationFactory();
        using var client = CreateClient(host);

        using var response = await client.GetAsync(new Uri(Item, UriKind.Relative));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.True(response.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.True(response.Headers.CacheControl!.NoStore);
    }

    [Fact]
    public async Task The_file_has_plain_numbers_whatever_the_language_of_the_server()
    {
        var culture = CultureInfo.DefaultThreadCurrentCulture;
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("da-DK");
        try
        {
            using var host = CreateHost();
            using var client = CreateClient(host);

            using var response = await client.GetAsync(new Uri("/api/v1/indexes/cs2-100/history.csv", UriKind.Relative));
            var lines = (await response.Content.ReadAsStringAsync()).TrimEnd('\n').Split('\n');

            Assert.Equal("text/csv", response.Content.Headers.ContentType!.MediaType);
            Assert.Equal("date,value,open,high,low", lines[0]);
            Assert.True(lines.Length > 2);
            Assert.All(lines.Skip(1), line => Assert.Matches(@"^\d{4}-\d\d-\d\d,\d+\.\d\d(,(\d+\.\d\d)?){3}$", line));
        }
        finally
        {
            CultureInfo.DefaultThreadCurrentCulture = culture;
        }
    }

    [Theory]
    [InlineData("/api/v1/games/no-such-game/items", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/games/cs2/items/no-such-item", HttpStatusCode.NotFound)]
    [InlineData(Item + "/variants/no-such-version/history", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/indexes/no-such-index", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/no-such-address", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/games/cs2/items?page=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/v1/games/cs2/items?pageSize=501", HttpStatusCode.BadRequest)]
    [InlineData(History + "?from=2026-12-30&to=2026-12-28", HttpStatusCode.BadRequest)]
    [InlineData(IndexValues + "?from=30-12-2026", HttpStatusCode.BadRequest)]
    public async Task An_error_is_one_a_program_can_read(string path, HttpStatusCode expected)
    {
        using var host = CreateHost();
        using var client = CreateClient(host);

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(expected, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType!.MediaType);
        Assert.NotEmpty(answer.RootElement.GetProperty("detail").GetString()!);
        Assert.True(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task A_request_over_the_limit_is_refused_with_the_time_to_wait_and_pages_are_not()
    {
        using var host = CreateHost(new() { ["Api:RequestsPerWindow"] = "2" });
        using var client = CreateClient(host);

        await ReadDatesAsync(client, History);
        await ReadDatesAsync(client, History);
        using var refused = await client.GetAsync(new Uri(History, UriKind.Relative));
        using var page = await client.GetAsync(new Uri("/api/docs/", UriKind.Relative));

        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.True(refused.Headers.RetryAfter!.Delta > TimeSpan.Zero);
        Assert.True(refused.Headers.Contains("Access-Control-Allow-Origin"));
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
    }

    [Fact]
    public async Task The_documentation_is_an_indexed_page_with_the_limits_from_configuration()
    {
        using var host = CreateHost(new() { ["Api:RequestsPerWindow"] = "47", ["Api:ItemHistoryDays"] = "61" });
        using var client = CreateClient(host);

        using var response = await client.GetAsync(new Uri("/api/docs/", UriKind.Relative));
        var html = await response.Content.ReadAsStringAsync();

        PublicPageAssertions.AssertPublicPage(response, html, "/api/docs/", "index, follow, max-image-preview:large", "public");
        var document = new HtmlParser().ParseDocument(html);
        var main = document.QuerySelector("main")!.TextContent;
        Assert.Contains("47 requests", main, StringComparison.Ordinal);
        Assert.Contains("up to 61 days back", main, StringComparison.Ordinal);
        Assert.Contains("<p>Data: <a href=\"https://virtualeconomyindex.com/\">virtualeconomyindex.com</a></p>", main, StringComparison.Ordinal);
        Assert.NotNull(document.QuerySelector("footer a[href='/api/docs/']"));
    }

    [Fact]
    public async Task Switched_off_there_is_no_interface_no_page_and_no_link()
    {
        using var host = CreateHost(new() { ["Features:PublicApi"] = "false" });
        using var client = CreateClient(host);

        using var figures = await client.GetAsync(new Uri("/api/v1/indexes", UriKind.Relative));
        using var page = await client.GetAsync(new Uri("/api/docs/", UriKind.Relative));
        var html = await page.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, figures.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, page.StatusCode);
        Assert.Null(new HtmlParser().ParseDocument(html).QuerySelector("footer a[href='/api/docs/']"));
    }

    private static async Task<IReadOnlyList<string>> ReadDatesAsync(HttpClient client, string path)
    {
        using var answer = JsonDocument.Parse(await client.GetStringAsync(new Uri(path, UriKind.Relative)));
        return answer.RootElement.GetProperty("data").GetProperty("closes").EnumerateArray().Select(close => close.GetProperty("date").GetString()!).ToList();
    }

    private static HttpClient CreateClient(WebApplicationFactory<Program> host) =>
        host.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

    /// <summary>The site on the clock of the sample data.</summary>
    private WebApplicationFactory<Program> CreateHost(Dictionary<string, string?>? settings = null) =>
        new HostingWebApplicationFactory(fixture.ConnectionString, settings).WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services.Replace(ServiceDescriptor.Singleton<TimeProvider>(fixture.TimeProvider))));
}
