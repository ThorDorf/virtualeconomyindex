using Microsoft.AspNetCore.Hosting;
using AngleSharp.Html.Dom;
using AngleSharp.Html.Parser;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.SiteFooter;

namespace VirtualEconomyIndex.Web.Tests.Layout.SiteHeader;

/// <summary>The header as the shared layout renders it (design document section 3.2).</summary>
public sealed class SiteHeaderMarkupTests : IClassFixture<SiteHeaderMarkupTests.Host>
{
    private readonly Host host;

    public SiteHeaderMarkupTests(Host host)
    {
        this.host = host;
    }

    [Fact]
    public async Task The_regions_are_in_the_desktop_order()
    {
        var (document, _) = await LoadAsync(host.WithProvider);

        var header = document.QuerySelector("header.site-header")!;
        Assert.Equal(
            ["a.site-header__logo", "details.games-menu", "nav.site-header__navigation", "div.site-header__search", "a.watchlist-link"],
            header.Children.Select(child => $"{child.LocalName}.{child.ClassName}"));
        Assert.NotNull(header.QuerySelector(".site-header__search form.search-box"));
    }

    [Fact]
    public async Task The_logo_links_home_with_the_sized_mark_and_the_live_text_wordmark()
    {
        var (document, _) = await LoadAsync(host.WithProvider);

        var logo = document.QuerySelector("a.site-header__logo")!;
        Assert.Equal("/", logo.GetAttribute("href"));
        var image = Assert.Single(logo.QuerySelectorAll("img"));
        Assert.Equal("/images/logo-mark.svg", image.GetAttribute("src"));
        Assert.Equal(string.Empty, image.GetAttribute("alt"));
        Assert.Equal("28", image.GetAttribute("width"));
        Assert.Equal("28", image.GetAttribute("height"));
        Assert.Equal("Virtual Economy Index", logo.QuerySelector(".site-header__wordmark")!.TextContent);
    }

    [Fact]
    public async Task One_primary_navigation_marks_the_current_section_and_the_games_come_from_the_menu_entries()
    {
        var (document, _) = await LoadAsync(host.WithProvider);

        var navigations = document.QuerySelectorAll("nav[aria-label=Primary]").ToList();
        Assert.Single(navigations);
        var links = navigations[0].QuerySelectorAll("a").ToList();
        Assert.Equal(["/other/", "/testing/", "/testing/layout-probe/deeper/"], links.Select(link => link.GetAttribute("href")));
        var current = links.Where(link => link.HasAttribute("aria-current")).ToList();
        Assert.Equal(["/testing/"], current.Select(link => link.GetAttribute("href")));
        Assert.Equal("page", current[0].GetAttribute("aria-current"));
        var gameLinks = document.QuerySelectorAll(".games-menu__tile").Select(link => link.GetAttribute("href"));
        Assert.Equal(["/cs2/"], gameLinks);
    }

    [Fact]
    public async Task There_is_no_account_region_and_no_sign_in_link_while_accounts_are_off()
    {
        var (document, _) = await LoadAsync(host.WithProvider);

        Assert.Null(document.QuerySelector(".site-header__account"));
        Assert.Empty(document.QuerySelectorAll("[data-sign-in-link], a[href^='/account/sign-in']"));
    }

    [Fact]
    public async Task With_accounts_on_the_account_region_holds_the_sign_in_link()
    {
        var (document, _) = await LoadAsync(host.WithAccounts);

        var account = document.QuerySelector("div.site-header__account")!;
        Assert.True(account.HasAttribute("data-account-region"));
        var signIn = account.QuerySelector("a[data-sign-in-link]")!;
        Assert.Equal("/account/sign-in/", signIn.GetAttribute("href"));
        Assert.Equal("button button--secondary button--small", signIn.ClassName);
        Assert.Equal("Sign in", signIn.TextContent.Trim());
    }

    [Fact]
    public async Task On_a_page_of_no_game_the_menu_reads_games_and_the_links_of_the_bar_are_also_in_it()
    {
        var (document, _) = await LoadAsync(host.WithProvider);

        Assert.Equal("Games", document.QuerySelector("summary.games-menu__trigger")!.TextContent.Trim());
        Assert.Equal(
            document.QuerySelectorAll(".site-header__list a").Select(link => link.GetAttribute("href")),
            document.QuerySelectorAll(".games-menu__site-links--in-header a").Select(link => link.GetAttribute("href")));
        Assert.Null(document.QuerySelector(".games-menu__game-links"));
        Assert.Null(document.QuerySelector(".games-menu[open]"));
    }

    [Fact]
    public async Task On_a_page_of_a_game_the_bar_names_the_game_and_holds_only_its_pages()
    {
        var (document, _) = await LoadAsync(host.WithProvider, gameSlug: "cs2");

        var trigger = document.QuerySelector("summary.games-menu__trigger--game")!;
        Assert.Equal("3", trigger.GetAttribute("data-item-tint"));
        Assert.Equal("/images/objects/crate-orange-256.webp", trigger.QuerySelector("img")!.GetAttribute("src"));
        Assert.Equal("Privacy", trigger.QuerySelector(".games-menu__name")!.TextContent);
        Assert.Equal("CS2", trigger.QuerySelector(".games-menu__short-name")!.TextContent);
        string[] pages = ["/cs2/", "/cs2/cases/"];
        Assert.Equal(pages, document.QuerySelectorAll(".site-header__list a").Select(link => link.GetAttribute("href")));
        Assert.Equal(pages, document.QuerySelectorAll(".games-menu__game-links a").Select(link => link.GetAttribute("href")));
        Assert.Equal(["/other/", "/testing/", "/testing/layout-probe/deeper/"], document.QuerySelectorAll(".games-menu__site-links a").Select(link => link.GetAttribute("href")));
        Assert.Equal("true", Assert.Single(document.QuerySelectorAll(".games-menu__tile")).GetAttribute("aria-current"));
    }

    [Fact]
    public async Task The_header_sets_no_cookie_and_is_identical_with_or_without_cookies()
    {
        var (plain, plainResponse) = await LoadAsync(host.WithProvider);
        var (withCookies, _) = await LoadAsync(host.WithProvider, "theme=light; display-currency=EUR; advertising-free=1; session=abc");

        Assert.False(plainResponse.Headers.Contains("Set-Cookie"));
        Assert.Equal(plain.QuerySelector("header.site-header")!.OuterHtml, withCookies.QuerySelector("header.site-header")!.OuterHtml);
    }

    [Fact]
    public async Task Without_a_navigation_provider_the_header_renders_with_no_list()
    {
        var (document, response) = await LoadAsync(host.WithoutProvider);

        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        var header = document.QuerySelector("header.site-header")!;
        Assert.Empty(header.QuerySelectorAll("ul.site-header__list"));
        Assert.Empty(header.QuerySelectorAll("nav"));
        Assert.Equal(["/"], header.QuerySelectorAll("a.site-header__logo, [data-sign-in-link]").Select(link => link.GetAttribute("href")));
        Assert.Empty(header.QuerySelectorAll(".games-menu__tile"));
        Assert.All(header.QuerySelectorAll("ul"), list => Assert.NotEmpty(list.Children));
    }

    private static async Task<(IHtmlDocument Document, HttpResponseMessage Response)> LoadAsync(WebApplicationFactory<Program> factory, string? cookie = null, string? gameSlug = null)
    {
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = false });
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(LayoutProbePage.RoutePath + (gameSlug is null ? null : "?game=" + gameSlug), UriKind.Relative));
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        return (await new HtmlParser().ParseDocumentAsync(await response.Content.ReadAsStringAsync()), response);
    }

    public sealed class Host : IDisposable
    {
        private readonly LayoutWebApplicationFactory layout = new();

        public Host()
        {
            WithProvider = Create(withProvider: true);
            WithoutProvider = Create(withProvider: false);
            WithAccounts = Create(withProvider: true, accountsEnabled: true);
        }

        public WebApplicationFactory<Program> WithProvider { get; }

        public WebApplicationFactory<Program> WithoutProvider { get; }

        /// <summary>Accounts switched on.</summary>
        public WebApplicationFactory<Program> WithAccounts { get; }

        public void Dispose() => layout.Dispose();

        private WebApplicationFactory<Program> Create(bool withProvider, bool accountsEnabled = false) => layout.Factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["Features:Accounts"] = accountsEnabled ? "true" : "false",
                }));
            builder.ConfigureTestServices(services =>
            {
                // The site's own pages register entries too; without them these tests do not change when a page is added.
                services.RemoveAll<INavigationEntryProvider>();
                if (withProvider)
                {
                    services.AddScoped<INavigationEntryProvider, HeaderProvider>();
                }
            });
        });
    }

    private sealed class HeaderProvider : INavigationEntryProvider
    {
        public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(CancellationToken cancellationToken)
        {
            IReadOnlyList<NavigationEntry> entries =
            [
                Entry(NavigationArea.Header, "LegalTerms", "/testing/", 2),
                Entry(NavigationArea.Header, "LegalPrivacy", "/other/", 1),
                Entry(NavigationArea.Header, "LegalCookies", "/testing/layout-probe/deeper/", 3),
                Entry(NavigationArea.HeaderGameMenu, "LegalPrivacy", "/cs2/", 1),
                Entry(NavigationArea.Game, "LegalTerms", "/cs2/", 0, "/cs2/"),
                Entry(NavigationArea.Game, "LegalCookies", "/cs2/cases/", 1, "/cs2/"),
                Entry(NavigationArea.Game, "LegalCookies", "/osrs/", 0, "/osrs/"),
                Entry(NavigationArea.Footer, "LegalTerms", "/footer-only/", 1),
            ];
            return ValueTask.FromResult(entries);
        }

        private static NavigationEntry Entry(NavigationArea area, string key, string path, int order, string? parentPath = null) =>
            new(area, key, typeof(SiteFooterViewComponent), path, order, parentPath);
    }
}
