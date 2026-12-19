using Microsoft.AspNetCore.Hosting;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.SiteFooter;
using VirtualEconomyIndex.Web.Tests.Layout;

namespace VirtualEconomyIndex.Web.Tests.Components.NavigationDrawer;

/// <summary>A real page with the header and the drawer (acceptance of DES-022: one dialog, no duplicate id, the script required once).</summary>
public sealed class NavigationDrawerLayoutTests : IDisposable
{
    private readonly LayoutWebApplicationFactory layout = new();

    public void Dispose() => layout.Dispose();

    [Fact]
    public async Task A_page_with_header_and_drawer_has_one_dialog_and_no_duplicate_identifier()
    {
        var document = await LoadAsync(currencyEnabled: true);

        Assert.Single(document.QuerySelectorAll("dialog"));
        Assert.Single(document.QuerySelectorAll("dialog.navigation-drawer"));
        var identifiers = document.QuerySelectorAll("[id]").Select(element => element.Id).ToList();
        var duplicates = identifiers.GroupBy(identifier => identifier, StringComparer.Ordinal).Where(group => group.Count() > 1).Select(group => group.Key).ToList();
        Assert.True(duplicates.Count == 0, "Duplicate ids: " + string.Join(", ", duplicates));
    }

    [Fact]
    public async Task The_drawer_follows_the_page_content_and_holds_the_same_links_as_the_header_and_the_currency_selector()
    {
        var document = await LoadAsync(currencyEnabled: true);

        var dialog = document.QuerySelector("dialog.navigation-drawer")!;
        Assert.Same(document.Body!.QuerySelector("#toast-region")!.ParentElement, dialog.ParentElement);
        Assert.Equal(
            document.QuerySelectorAll("header.site-header nav a").Select(link => link.GetAttribute("href")),
            dialog.QuerySelectorAll("nav a").Select(link => link.GetAttribute("href")));
        Assert.Equal(["/testing/"], dialog.QuerySelectorAll("nav a[aria-current=page]").Select(link => link.GetAttribute("href")));
        Assert.NotNull(dialog.QuerySelector(".currency-selector"));
        Assert.Equal(["/", "/cs2/"], dialog.QuerySelectorAll(".game-switcher .menu__item").Select(link => link.GetAttribute("href")));
        Assert.Equal(1, document.QuerySelectorAll("script[src*='header-menu']").Length);
    }

    [Fact]
    public async Task The_currency_selector_follows_the_feature_flag()
    {
        var document = await LoadAsync(currencyEnabled: false);

        Assert.Empty(document.QuerySelectorAll("dialog.navigation-drawer .currency-selector"));
    }

    private async Task<AngleSharp.Html.Dom.IHtmlDocument> LoadAsync(bool currencyEnabled)
    {
        using var factory = layout.Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["Features:CurrencySelector"] = currencyEnabled ? "true" : "false" }));
            builder.ConfigureTestServices(services => services.AddScoped<INavigationEntryProvider, HeaderProvider>());
        });
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        using var response = await client.GetAsync(new Uri(LayoutProbePage.RoutePath, UriKind.Relative));
        response.EnsureSuccessStatusCode();
        return await new HtmlParser().ParseDocumentAsync(await response.Content.ReadAsStringAsync());
    }

    private sealed class HeaderProvider : INavigationEntryProvider
    {
        public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<NavigationEntry> entries =
            [
                Entry(NavigationArea.Header, "LegalTerms", "/testing/", 2),
                Entry(NavigationArea.Header, "LegalPrivacy", "/other/", 1),
                Entry(NavigationArea.HeaderGameMenu, "LegalPrivacy", "/cs2/", 1),
            ];
            return ValueTask.FromResult(entries);
        }

        private static NavigationEntry Entry(NavigationArea area, string key, string path, int order) =>
            new(area, key, typeof(SiteFooterViewComponent), path, order, null);
    }
}
