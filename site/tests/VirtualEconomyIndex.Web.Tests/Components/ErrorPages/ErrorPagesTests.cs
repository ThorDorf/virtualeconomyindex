using System.Net;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Pages.Errors;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Tests.StyleGuide;

namespace VirtualEconomyIndex.Web.Tests.Components.ErrorPages;

/// <summary>The 404 and 500 pages and the static 500 file (task DES-071). Cases: <c>not-found</c>, <c>server-error</c>.</summary>
public sealed class ErrorPagesTests : IDisposable
{
    private readonly HostingWebApplicationFactory hostingFactory = new();
    private readonly WebApplicationFactory<Program> factory;

    /// <summary>The site with one header entry of its own instead of the real ones.</summary>
    public ErrorPagesTests() => factory = hostingFactory.WithWebHostBuilder(builder =>
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<INavigationEntryProvider>();
            services.AddScoped<INavigationEntryProvider, HeaderProvider>();
        }));

    public void Dispose()
    {
        factory.Dispose();
        hostingFactory.Dispose();
    }

    [Fact]
    public async Task An_unknown_url_answers_404_with_the_page_body_and_one_heading()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/this-page-does-not-exist/", UriKind.Relative));
        var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var headings = document.QuerySelectorAll("h1");
        Assert.Single(headings);
        Assert.Equal("Page not found", headings[0].TextContent);
        Assert.Equal(
            "The address may be wrong, or the page may have moved.",
            document.QuerySelector(".error-page__text")?.TextContent);
    }

    [Fact]
    public async Task A_post_to_the_error_page_itself_answers_with_the_page()
    {
        using var client = factory.CreateClient();

        using var response = await client.PostAsync(new Uri("/errors/404/", UriKind.Relative), new FormUrlEncodedContent([new("key", "value")]));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Page not found", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_404_page_offers_search_the_home_link_and_every_page_of_the_header()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/this-page-does-not-exist/", UriKind.Relative));
        var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());

        var form = document.QuerySelector(".error-page form.search-box");
        Assert.NotNull(form);
        Assert.NotNull(form.QuerySelector("input#error-search-input"));
        var links = document.QuerySelectorAll(".error-page__links a").Select(link => link.GetAttribute("href") ?? string.Empty).ToArray();
        Assert.Equal(["/", "/header-page/", "/play/higher-or-lower/"], links);
    }

    [Fact]
    public async Task The_500_page_states_the_error_and_prints_a_request_identifier()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/errors/500/", UriKind.Relative));
        var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());

        Assert.Equal("Something went wrong", Assert.Single(document.QuerySelectorAll("h1")).TextContent);
        Assert.Equal(
            "The error is on our side and has been logged. Try again in a minute.",
            document.QuerySelector(".error-page__text")?.TextContent);
        var reload = document.QuerySelector(".error-page__actions a.button--secondary");
        Assert.NotNull(reload);
        Assert.Equal("Reload page", reload.TextContent.Trim());
        var identifier = document.QuerySelector(".error-page__identifier")?.TextContent ?? string.Empty;
        Assert.StartsWith("Request identifier: ", identifier, StringComparison.Ordinal);
        Assert.True(identifier.Length > "Request identifier: ".Length);
    }

    [Theory]
    [InlineData("/this-page-does-not-exist/")]
    [InlineData("/errors/404/")]
    [InlineData("/errors/500/")]
    public async Task Both_pages_are_noindex_and_render_no_advertising_slot(string path)
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));
        var document = new HtmlParser().ParseDocument(await response.Content.ReadAsStringAsync());

        var robots = document.QuerySelectorAll("meta[name='robots']");
        Assert.Single(robots);
        Assert.Contains("noindex", robots[0].GetAttribute("content"), StringComparison.Ordinal);
        Assert.Empty(document.QuerySelectorAll(".advertising-slot"));
    }

    [Fact]
    public async Task The_static_500_file_has_no_http_reference_and_no_script()
    {
        var path = Path.Combine(RepositoryRoot(), "site", "src", "VirtualEconomyIndex.Web", "wwwroot", "errors", "500.html");

        var html = await File.ReadAllTextAsync(path);

        Assert.DoesNotContain("http", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Something went wrong", html, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("error-page--not-found", "Page not found")]
    [InlineData("error-page--server-error", "Something went wrong")]
    public async Task The_style_guide_renders_the_shared_body(string caseName, string heading)
    {
        using var styleGuideFactory = new StyleGuideApplicationFactory();
        var document = await StyleGuideDocument.LoadAsync(styleGuideFactory, "error-page");

        Assert.Equal(heading, document.Case(caseName).QuerySelector("h1")?.TextContent);
    }

    private sealed class HeaderProvider : INavigationEntryProvider
    {
        public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<NavigationEntry> entries =
                [new NavigationEntry(NavigationArea.Header, "LinkHome", typeof(ErrorPageBodyModel), "/header-page/", 1, null)];
            return ValueTask.FromResult(entries);
        }
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "site", "VirtualEconomyIndex.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("The repository root was not found.");
    }
}
