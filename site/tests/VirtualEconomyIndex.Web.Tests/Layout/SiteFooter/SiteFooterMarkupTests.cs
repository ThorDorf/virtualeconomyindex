using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Tests.Components.Navigation;

namespace VirtualEconomyIndex.Web.Tests.Layout.SiteFooter;

/// <summary>The footer as the shared layout renders it (design document section 3.3).</summary>
public sealed class SiteFooterMarkupTests : IClassFixture<SiteFooterMarkupTests.Host>
{
    /// <summary>Section 5.4 of the data sources and compliance document, word for word.</summary>
    public const string DisclaimerText = "virtualeconomyindex.com is an independent price index. It is not affiliated with, endorsed by or sponsored by Valve Corporation or any marketplace listed. Steam and Counter-Strike are trademarks or registered trademarks of Valve Corporation. All other trademarks belong to their owners. Prices come from the sources named beside them, may be delayed and are for information only.";

    private readonly Host host;

    public SiteFooterMarkupTests(Host host)
    {
        this.host = host;
    }

    [Fact]
    public async Task The_navigation_holds_one_open_details_element_per_column_with_plain_links()
    {
        var document = await LoadAsync(host.Disabled);

        var navigation = document.QuerySelector("footer.site-footer #site-navigation")!;
        Assert.Equal("NAV", navigation.TagName);
        Assert.Equal("Site", navigation.GetAttribute("aria-label"));
        var columns = navigation.QuerySelectorAll("details.site-footer__column").ToList();
        var registeredEntries = await RegisteredEntriesAsync(host.Disabled);
        var registeredLinks = registeredEntries.Where(entry => entry.Area == NavigationArea.Footer && entry.ParentPath is not null).ToList();
        var registeredHeadingPaths = registeredEntries.Select(entry => entry.Path).ToHashSet(StringComparer.Ordinal);
        var registeredColumnCount = registeredLinks
            .Select(entry => entry.ParentPath!)
            .Distinct(StringComparer.Ordinal)
            .Count(parent => parent is not ("/cs2/" or "/tools/") && registeredHeadingPaths.Contains(parent));
        var registeredLinkPaths = registeredLinks.Select(entry => entry.Path).ToHashSet(StringComparer.Ordinal);
        Assert.Equal(2 + registeredColumnCount, columns.Count);
        Assert.All(columns, column => Assert.True(column.HasAttribute("open")));
        Assert.Equal(["Privacy", "Terms"], columns.Select(column => column.QuerySelector("summary")!.TextContent.Trim()).Take(2));
        Assert.Equal(
            ["/cs2/sample/", "/cs2/movers/", "/tools/fees/"],
            navigation.QuerySelectorAll("a").Select(link => link.GetAttribute("href")!).Where(path => !registeredLinkPaths.Contains(path)));
    }

    [Fact]
    public async Task The_five_regions_are_in_the_order_of_the_design_document()
    {
        var document = await LoadAsync(host.Disabled);

        var inner = document.QuerySelector("footer.site-footer")!;
        Assert.Equal(
            ["nav#site-navigation", "div.site-footer__legal", "p.site-footer__data-line", "p.footer__disclaimer", "p.site-footer__operator"],
            inner.Children.Select(child => child.Id is { Length: > 0 } id ? $"{child.LocalName}#{id}" : $"{child.LocalName}.{child.ClassName}"));
    }

    [Fact]
    public async Task The_legal_row_links_to_the_five_legal_pages()
    {
        var document = await LoadAsync(host.Disabled);

        var links = document.QuerySelectorAll(".site-footer__legal a");
        Assert.Equal(
            ["/legal/privacy/", "/legal/terms/", "/legal/cookies/", "/legal/affiliate-disclosure/", "/legal/accessibility/"],
            links.Select(link => link.GetAttribute("href")));
        Assert.Equal(
            ["Privacy", "Terms", "Cookies", "Affiliate disclosure", "Accessibility"],
            links.Select(link => link.TextContent));
    }

    [Fact]
    public async Task Without_served_pages_the_legal_row_and_the_data_line_have_no_links()
    {
        var document = await LoadAsync(host.NothingServed);

        Assert.Empty(document.QuerySelectorAll(".site-footer__legal a"));
        Assert.Null(document.QuerySelector("p.site-footer__data-line a"));
        Assert.StartsWith("Prices come from the marketplaces named beside each price.", document.QuerySelector("p.site-footer__data-line")!.TextContent, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_data_line_links_to_the_data_sources_page()
    {
        var document = await LoadAsync(host.Disabled);

        var line = document.QuerySelector("p.site-footer__data-line")!;
        Assert.StartsWith("Prices come from the marketplaces named beside each price. Exchange rates: European Central Bank.", line.TextContent, StringComparison.Ordinal);
        Assert.Equal("/methodology/data-sources/", line.QuerySelector("a")!.GetAttribute("href"));
    }

    [Fact]
    public async Task The_disclaimer_is_the_exact_text_of_the_compliance_document()
    {
        var document = await LoadAsync(host.Disabled);

        Assert.Equal(DisclaimerText, document.QuerySelector("p.footer__disclaimer")!.TextContent);
    }

    [Fact]
    public async Task The_operator_line_has_the_operator_the_contact_address_the_year_and_the_charts_attribution()
    {
        var document = await LoadAsync(host.Disabled);

        var line = document.QuerySelector("p.site-footer__operator")!;
        Assert.StartsWith("Virtual Economy Index · contact@virtualeconomyindex.com · © ", line.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("TO BE SUPPLIED", line.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("·  ·", line.TextContent, StringComparison.Ordinal);
        Assert.Contains("© " + DateTimeOffset.UtcNow.Year, line.TextContent, StringComparison.Ordinal);
        var attribution = line.QuerySelector("a")!;
        Assert.Equal("Charts by TradingView", attribution.TextContent);
        Assert.Equal("https://www.tradingview.com/", attribution.GetAttribute("href"));
    }

    [Fact]
    public async Task The_consent_button_is_absent_when_the_consent_platform_is_not_enabled()
    {
        var document = await LoadAsync(host.Disabled);

        Assert.Null(document.QuerySelector("[data-consent-settings]"));
    }

    [Fact]
    public async Task The_consent_button_is_a_tertiary_button_when_the_consent_platform_is_enabled()
    {
        var document = await LoadAsync(host.Enabled);

        var button = document.QuerySelector("[data-consent-settings]")!;
        Assert.Equal("BUTTON", button.TagName);
        Assert.Equal("button", button.GetAttribute("type"));
        Assert.Equal("button button--tertiary button--medium", button.ClassName);
        Assert.Equal("Cookie settings", button.TextContent.Trim());
        Assert.Same(document.QuerySelector(".site-footer__legal"), button.ParentElement);
    }

    /// <summary>The header and footer entries of the providers the site registers itself (for example the "Company" column of WEB-010).</summary>
    private static async Task<IReadOnlyList<NavigationEntry>> RegisteredEntriesAsync(WebApplicationFactory<Program> factory)
    {
        using var scope = factory.Services.CreateScope();
        var entries = new List<NavigationEntry>();
        foreach (var provider in scope.ServiceProvider.GetServices<INavigationEntryProvider>().Where(provider => provider is not FooterProvider))
        {
            entries.AddRange((await provider.GetEntriesAsync(CancellationToken.None)).Where(entry => entry.Area is NavigationArea.Header or NavigationArea.Footer));
        }

        return entries;
    }

    private static async Task<IHtmlDocument> LoadAsync(WebApplicationFactory<Program> factory)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        using var response = await client.GetAsync(new Uri(LayoutProbePage.RoutePath, UriKind.Relative));
        response.EnsureSuccessStatusCode();
        return await new HtmlParser().ParseDocumentAsync(await response.Content.ReadAsStringAsync());
    }

    public sealed class Host : IDisposable
    {
        private readonly LayoutWebApplicationFactory layout = new();

        public Host()
        {
            Disabled = Create(false, FakeNavigationTargetAvailability.All);
            Enabled = Create(true, FakeNavigationTargetAvailability.All);
            NothingServed = Create(false, FakeNavigationTargetAvailability.None);
        }

        /// <summary>Consent off; every link target answers.</summary>
        public WebApplicationFactory<Program> Disabled { get; }

        /// <summary>Consent on; every link target answers.</summary>
        public WebApplicationFactory<Program> Enabled { get; }

        /// <summary>Consent off; no content page is served.</summary>
        public WebApplicationFactory<Program> NothingServed { get; }

        public void Dispose() => layout.Dispose();

        private WebApplicationFactory<Program> Create(bool consentEnabled, INavigationTargetAvailability availability) => layout.Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Consent:Enabled"] = consentEnabled ? "true" : "false" }));
            builder.ConfigureTestServices(services =>
            {
                services.AddScoped<INavigationEntryProvider, FooterProvider>();
                services.AddSingleton(availability);
            });
        });
    }

    private sealed class FooterProvider : INavigationEntryProvider
    {
        public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<NavigationEntry> entries =
            [
                Entry(NavigationArea.Footer, "LegalTerms", "/tools/", 20, null),
                Entry(NavigationArea.Footer, "LegalPrivacy", "/cs2/", 10, null),
                Entry(NavigationArea.Footer, "LegalCookies", "/cs2/sample/", 1, "/cs2/"),
                Entry(NavigationArea.Footer, "LegalAccessibility", "/cs2/movers/", 2, "/cs2/"),
                Entry(NavigationArea.Footer, "LegalAffiliateDisclosure", "/tools/fees/", 1, "/tools/"),
            ];
            return ValueTask.FromResult(entries);
        }

        private static NavigationEntry Entry(NavigationArea area, string key, string path, int order, string? parentPath) =>
            new(area, key, typeof(Web.Components.SiteFooter.SiteFooterViewComponent), path, order, parentPath);
    }
}
