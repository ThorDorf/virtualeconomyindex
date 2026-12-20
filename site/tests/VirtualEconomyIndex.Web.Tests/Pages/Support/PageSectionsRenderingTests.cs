using System.Net;
using AngleSharp.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;

namespace VirtualEconomyIndex.Web.Tests.Pages.Support;

/// <summary>The section host and the two shared partials, rendered by a real Web host (task WEB-007 steps 2 to 4).</summary>
public sealed class PageSectionsRenderingTests : IClassFixture<PageSectionsRenderingTests.Host>
{
    private readonly Host host;

    public PageSectionsRenderingTests(Host host)
    {
        this.host = host;
    }

    [Fact]
    public async Task A_test_page_renders_its_two_sections_in_order_and_survives_a_broken_section()
    {
        var document = await LoadAsync(PageSectionsProbePage.RoutePath);

        var sections = document.QuerySelectorAll("[data-test=sections] section");
        Assert.Equal(["early section of probe", "late section of probe"], sections.Select(section => section.TextContent));
        Assert.Equal(["other", "probe"], sections.Select(section => section.GetAttribute("data-partial")));
    }

    [Fact]
    public async Task The_range_partial_renders_only_the_sections_from_its_lower_bound_and_below_its_upper_bound()
    {
        var lower = await LoadAsync(PageSectionsProbePage.RoutePath + "?from=0&to=300");
        var upper = await LoadAsync(PageSectionsProbePage.RoutePath + "?from=300&to=400");
        var none = await LoadAsync(PageSectionsProbePage.RoutePath + "?from=400&to=500");

        Assert.Equal(["early section of probe"], lower.QuerySelectorAll("[data-test=sections] section").Select(section => section.TextContent));
        Assert.Equal(["late section of probe"], upper.QuerySelectorAll("[data-test=sections] section").Select(section => section.TextContent));
        Assert.Empty(none.QuerySelectorAll("[data-test=sections] *"));
    }

    [Fact]
    public async Task The_data_updated_line_shows_the_instant_in_a_time_element()
    {
        var document = await LoadAsync(PageSectionsProbePage.RoutePath + "?updated=2027-01-01T12:05:00Z");

        var paragraph = document.QuerySelector("[data-test=updated] p")!;
        var time = paragraph.QuerySelector("time")!;
        Assert.Equal("Daily data updated 1 Jan 2027, 12:05 UTC", paragraph.TextContent.Trim());
        Assert.Equal("2027-01-01T12:05:00Z", time.GetAttribute("datetime"));
        Assert.Equal("1 Jan 2027, 12:05 UTC", time.TextContent);
    }

    private async Task<IDocument> LoadAsync(string path)
    {
        using var client = host.Factory.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        using var response = await client.GetAsync(path);
        var html = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"GET {path} returned {(int)response.StatusCode}: {html}");
        return await new HtmlParser().ParseDocumentAsync(html);
    }

    public sealed class Host : IDisposable
    {
        public PageSupportWebApplicationFactory Factory { get; } = new();

        public void Dispose() => Factory.Dispose();
    }
}
