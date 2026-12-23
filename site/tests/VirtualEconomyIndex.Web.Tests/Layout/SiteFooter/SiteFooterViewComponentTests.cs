using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewComponents;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Components.Navigation;
using VirtualEconomyIndex.Web.Components.SiteFooter;
using VirtualEconomyIndex.Web.Features.Consent;
using VirtualEconomyIndex.Web.Tests.Components.Navigation;

namespace VirtualEconomyIndex.Web.Tests.Layout.SiteFooter;

/// <summary>The column rule, the column order and the disclaimer choice of the footer view component (task DES-023).</summary>
public sealed class SiteFooterViewComponentTests
{
    private static NavigationEntry Entry(NavigationArea area, string labelKey, string path, int order, string? parentPath) =>
        new(area, labelKey, typeof(SiteFooterViewComponent), path, order, parentPath);

    [Fact]
    public async Task A_column_is_one_parent_path_and_the_columns_follow_the_order_of_their_heading_entries()
    {
        var footer = new[]
        {
            Entry(NavigationArea.Footer, "LegalTerms", "/tools/", 20, null),
            Entry(NavigationArea.Footer, "LegalPrivacy", "/cs2/", 10, null),
            Entry(NavigationArea.Footer, "LegalCookies", "/cs2/cases/", 1, "/cs2/"),
            Entry(NavigationArea.Footer, "LegalAccessibility", "/cs2/movers/", 2, "/cs2/"),
            Entry(NavigationArea.Footer, "LegalAffiliateDisclosure", "/tools/fees/", 1, "/tools/"),
        };

        var (model, _) = await InvokeAsync(footer, []);

        Assert.Equal(["Privacy", "Terms"], model.Columns.Select(column => column.Heading));
        Assert.Equal(["/cs2/cases/", "/cs2/movers/"], model.Columns[0].Links.Select(link => link.Path));
        Assert.Equal(["Cookies", "Accessibility"], model.Columns[0].Links.Select(link => link.Text));
        Assert.Equal(["/tools/fees/"], model.Columns[1].Links.Select(link => link.Path));
    }

    [Fact]
    public async Task A_heading_may_be_a_header_entry()
    {
        var footer = new[] { Entry(NavigationArea.Footer, "LegalCookies", "/learn/glossary/", 1, "/learn/") };
        var header = new[] { Entry(NavigationArea.Header, "LegalTerms", "/learn/", 5, null) };

        var (model, _) = await InvokeAsync(footer, header);

        var column = Assert.Single(model.Columns);
        Assert.Equal("Terms", column.Heading);
    }

    [Fact]
    public async Task The_footer_may_name_a_column_itself()
    {
        var footer = new[] { Entry(NavigationArea.Footer, "LegalCookies", "/marketplaces/", 1, "/indexes/") };
        var header = new[] { Entry(NavigationArea.Header, "LegalTerms", "/indexes/", 5, null) };

        var (model, _) = await InvokeAsync(footer, header);

        Assert.Equal("Explore", Assert.Single(model.Columns).Heading);
    }

    [Fact]
    public async Task A_group_without_a_heading_entry_is_skipped_and_logged_as_a_warning_once()
    {
        // A group path of its own: the component remembers the logged groups for the life of the process.
        var orphanPath = "/orphan-" + Guid.NewGuid().ToString("N") + "/";
        var footer = new[]
        {
            Entry(NavigationArea.Footer, "LegalPrivacy", "/cs2/", 1, null),
            Entry(NavigationArea.Footer, "LegalCookies", "/cs2/cases/", 1, "/cs2/"),
            Entry(NavigationArea.Footer, "LegalTerms", orphanPath + "page/", 1, orphanPath),
        };

        var (model, logger) = await InvokeAsync(footer, []);
        var (secondModel, secondLogger) = await InvokeAsync(footer, []);

        Assert.Equal(["Privacy"], model.Columns.Select(column => column.Heading));
        var warning = Assert.Single(logger.Messages);
        Assert.Equal(LogLevel.Warning, warning.Level);
        Assert.Contains(orphanPath, warning.Text, StringComparison.Ordinal);
        Assert.Equal(["Privacy"], secondModel.Columns.Select(column => column.Heading));
        Assert.Empty(secondLogger.Messages);
    }

    [Fact]
    public async Task The_default_disclaimer_is_used_without_a_game_or_when_the_game_has_no_text()
    {
        var (withoutGame, _) = await InvokeAsync([], [], gameSlug: null);
        var (unknownGame, _) = await InvokeAsync([], [], gameSlug: "game-without-text");

        Assert.Equal(SiteFooterMarkupTests.DisclaimerText, withoutGame.Disclaimer);
        Assert.Equal(SiteFooterMarkupTests.DisclaimerText, unknownGame.Disclaimer);
    }

    [Theory]
    [InlineData("osrs", "not affiliated with, endorsed by or sponsored by Jagex Limited")]
    [InlineData("poe", "isn't affiliated with or endorsed by Grinding Gear Games in any way")]
    [InlineData("poe2", "isn't affiliated with or endorsed by Grinding Gear Games in any way")]
    [InlineData("hypixel-skyblock", "not affiliated with, endorsed by or sponsored by Hypixel Inc., Mojang or Microsoft")]
    public async Task The_disclaimer_of_another_game_names_its_owner(string gameSlug, string statement)
    {
        var (model, _) = await InvokeAsync([], [], gameSlug: gameSlug);

        Assert.Contains(statement, model.Disclaimer, StringComparison.Ordinal);
        Assert.DoesNotContain("Valve", model.Disclaimer, StringComparison.Ordinal);
    }

    [Fact]
    public async Task The_disclaimer_of_the_current_game_is_used_when_the_resource_exists()
    {
        var (model, _) = await InvokeAsync([], [], gameSlug: "cs2", extraResources: new Dictionary<string, string> { ["Disclaimercs2"] = "Game text." });

        Assert.Equal("Game text.", model.Disclaimer);
    }

    [Fact]
    public async Task A_legal_page_that_is_not_served_has_no_link()
    {
        var (model, _) = await InvokeAsync([], [], availability: FakeNavigationTargetAvailability.Only("/legal/terms/", "/legal/cookies/"));

        Assert.Equal(["/legal/terms/", "/legal/cookies/"], model.LegalLinks.Select(link => link.Path));
    }

    [Fact]
    public async Task The_data_line_has_no_link_while_the_data_sources_page_is_not_served()
    {
        var (withoutPage, _) = await InvokeAsync([], [], availability: FakeNavigationTargetAvailability.None);
        var (withPage, _) = await InvokeAsync([], [], availability: FakeNavigationTargetAvailability.Only("/methodology/data-sources/"));

        Assert.Empty(withoutPage.LegalLinks);
        Assert.Null(withoutPage.DataLineLinkPath);
        Assert.Equal("/methodology/data-sources/", withPage.DataLineLinkPath);
    }

    [Fact]
    public async Task The_year_comes_from_the_display_clock()
    {
        var (model, _) = await InvokeAsync([], []);

        Assert.Equal("© 2031", model.CopyrightText);
    }

    private static async Task<(SiteFooterViewModel Model, CapturingLogger Logger)> InvokeAsync(
        IReadOnlyList<NavigationEntry> footer,
        IReadOnlyList<NavigationEntry> header,
        string? gameSlug = null,
        IReadOnlyDictionary<string, string>? extraResources = null,
        INavigationTargetAvailability? availability = null)
    {
        var resources = SiteFooterResources.Read();
        foreach (var resource in extraResources ?? new Dictionary<string, string>())
        {
            resources[resource.Key] = resource.Value;
        }

        var logger = new CapturingLogger();
        var component = new SiteFooterViewComponent(
            new FakeNavigationService(footer, header),
            availability ?? FakeNavigationTargetAvailability.All,
            new FakeLocalizerFactory(resources),
            new FakeLocalizer(resources),
            new FakeSharedLocalizer(),
            new ConfigurationBuilder().Build(),
            new FixedClock(new DateTimeOffset(2031, 3, 4, 5, 6, 7, TimeSpan.Zero)),
            Options.Create(new ConsentOptions()),
            logger);

        var httpContext = new DefaultHttpContext();
        var viewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary());
        if (gameSlug is not null)
        {
            viewData[LayoutViewDataKeys.CurrentGameSlug] = gameSlug;
        }

        var viewContext = new ViewContext(
            new ActionContext(httpContext, new RouteData(), new ActionDescriptor()),
            new FakeView(),
            viewData,
            new TempDataDictionary(httpContext, new FakeTempDataProvider()),
            TextWriter.Null,
            new HtmlHelperOptions());
        component.ViewComponentContext = new ViewComponentContext(
            new ViewComponentDescriptor(),
            new Dictionary<string, object?>(),
            System.Text.Encodings.Web.HtmlEncoder.Default,
            viewContext,
            TextWriter.Null);

        var result = Assert.IsType<ViewViewComponentResult>(await component.InvokeAsync());
        return (Assert.IsType<SiteFooterViewModel>(result.ViewData!.Model), logger);
    }

    private sealed class FakeNavigationService(IReadOnlyList<NavigationEntry> footer, IReadOnlyList<NavigationEntry> header) : INavigationService
    {
        public ValueTask<IReadOnlyList<NavigationEntry>> GetEntriesAsync(NavigationArea area, CancellationToken cancellationToken) =>
            ValueTask.FromResult(area switch
            {
                NavigationArea.Footer => footer,
                NavigationArea.Header => header,
                _ => [],
            });
    }

    private sealed class FakeSharedLocalizer : IStringLocalizer<Shared>
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    private sealed class FixedClock(DateTimeOffset now) : IDisplayClock
    {
        public DateTimeOffset UtcNow => now;
    }

    private sealed class FakeLocalizer(IReadOnlyDictionary<string, string> resources) : IStringLocalizer<SiteFooterViewComponent>
    {
        public LocalizedString this[string name] =>
            resources.TryGetValue(name, out var value) ? new LocalizedString(name, value, false) : new LocalizedString(name, name, true);

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
            resources.Select(resource => new LocalizedString(resource.Key, resource.Value, false));
    }

    private sealed class FakeLocalizerFactory(IReadOnlyDictionary<string, string> resources) : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new FakeLocalizer(resources);

        public IStringLocalizer Create(string baseName, string location) => new FakeLocalizer(resources);
    }

    private sealed class FakeView : Microsoft.AspNetCore.Mvc.ViewEngines.IView
    {
        public string Path => "/fake";

        public Task RenderAsync(ViewContext context) => Task.CompletedTask;
    }

    private sealed class FakeTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }

    internal sealed record LoggedMessage(LogLevel Level, string Text);

    internal sealed class CapturingLogger : ILogger<SiteFooterViewComponent>
    {
        public List<LoggedMessage> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Messages.Add(new LoggedMessage(logLevel, formatter(state, exception)));
    }
}
