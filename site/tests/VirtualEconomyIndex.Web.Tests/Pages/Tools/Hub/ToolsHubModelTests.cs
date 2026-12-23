using System.Globalization;
using System.Resources;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Tools.Hub;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

public sealed class ToolsHubModelTests
{
    [Fact]
    public async Task The_hub_lists_the_tools_of_the_game_in_order_and_fills_the_metadata()
    {
        var model = CreateModel(
            "cs2",
            [new FakeToolDescriptor("cs2", "second-tool", 2), new FakeToolDescriptor("rust", "rust-tool", 0), new FakeToolDescriptor("cs2", "first-tool", 1)]);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(["/cs2/tools/first-tool/", "/cs2/tools/second-tool/"], model.Cards.Select(card => card.Url).ToList());
        Assert.Equal("/cs2/tools/", model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(
            [("BreadcrumbHome", "/"), ("Counter-Strike 2", "/cs2/"), ("BreadcrumbTools", null)],
            model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)).ToList());
        Assert.Equal(
            [("BreadcrumbHome", "/"), ("Counter-Strike 2", "/cs2/"), ("BreadcrumbTools", null)],
            model.Trail.Select(item => (item.Text, item.Url)).ToList());
        Assert.Contains("prices:7", model.Metadata.CacheTags);
    }

    [Fact]
    public async Task The_hub_is_not_found_when_the_game_has_no_tools()
    {
        var model = CreateModel("cs2", [new FakeToolDescriptor("rust", "rust-tool", 0)]);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
        Assert.Empty(model.Cards);
    }

    [Fact]
    public async Task The_hub_is_not_found_when_the_game_is_not_released()
    {
        var model = CreateModel("cs2", [new FakeToolDescriptor("cs2", "first-tool", 1)], releasedGames: []);

        var result = await model.OnGetAsync(CancellationToken.None);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task A_tool_on_another_page_follows_the_tool_pages()
    {
        var options = new ToolsOptions { LinkedTools = { ["cs2"] = [new LinkedToolOptions { Key = "ladder", Path = "/cs2/#ladder" }] } };
        var model = CreateModel("cs2", [new FakeToolDescriptor("cs2", "first-tool", 1)], options: options);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(["/cs2/tools/first-tool/", "/cs2/#ladder"], model.Cards.Select(card => card.Url));
        Assert.Equal("Linked:ladder:Title", model.Cards[1].Title);
    }

    [Fact]
    public void The_title_and_description_stay_within_the_length_limits()
    {
        var assembly = typeof(ToolsHubModel).Assembly;
        var resources = new ResourceManager("VirtualEconomyIndex.Web.Resources.Pages.Tools.Hub.ToolsHubModel", assembly);

        foreach (var suffix in new[] { string.Empty, ".cs2" })
        {
            var title = string.Format(CultureInfo.InvariantCulture, resources.GetString("Title" + suffix, CultureInfo.InvariantCulture)!, "Old School RuneScape");
            var description = string.Format(CultureInfo.InvariantCulture, resources.GetString("Description" + suffix, CultureInfo.InvariantCulture)!, "Old School RuneScape");
            Assert.True(title.Length <= 60, $"The title has {title.Length} characters.");
            Assert.True(description.Length <= 155, $"The description has {description.Length} characters.");
        }
    }

    [Fact]
    public async Task A_card_shows_the_answer_of_its_tool_and_otherwise_its_sentence()
    {
        var model = CreateModel(
            "cs2",
            [new FakeToolDescriptor("cs2", "answered", 1), new FakeToolDescriptor("cs2", "silent", 2)],
            highlights: [new FakeHighlight("answered", new ToolHighlight("Now", "$5.00")), new FakeHighlight("silent", null), new FakeHighlight("elsewhere", new ToolHighlight("Now", "$1.00"))]);

        await model.OnGetAsync(CancellationToken.None);

        Assert.Equal(["$5.00", null], model.Cards.Select(card => card.Highlight?.Value));
    }

    private sealed class FakeHighlight(string toolSlug, ToolHighlight? answer) : IToolHighlight
    {
        public string ToolSlug => toolSlug;

        public Task<ToolHighlight?> GetAsync(string gameSlug, CancellationToken cancellationToken) => Task.FromResult(answer);
    }

    private static ToolsHubModel CreateModel(
        string gameSlug,
        IReadOnlyList<IToolDescriptor> descriptors,
        IReadOnlyList<GameListEntryReadModel>? releasedGames = null,
        ToolsOptions? options = null,
        IReadOnlyList<IToolHighlight>? highlights = null)
    {
        var games = releasedGames ?? [new GameListEntryReadModel(7, "cs2", "Counter-Strike 2", "CS2", 10)];
        var context = ToolTestSupport.Context(new FakeGameListQuery(games), new KeyLocalizerFactory(), new KeyLocalizer<ToolShared>(), descriptors, options);
        var model = new ToolsHubModel(context, highlights ?? [], new FakeItemPictureColour(), new KeyLocalizer<ToolsHubModel>())
        {
            GameSlug = gameSlug,
            PageContext = new PageContext
            {
                HttpContext = new DefaultHttpContext(),
                ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
            },
        };
        return model;
    }

    private sealed class FakeGameListQuery(IReadOnlyList<GameListEntryReadModel> games) : IGameListQuery
    {
        public Task<GameListReadModel> GetAsync(CancellationToken cancellationToken) => Task.FromResult(new GameListReadModel(games));
    }

    private sealed class KeyLocalizerFactory : IStringLocalizerFactory
    {
        public IStringLocalizer Create(Type resourceSource) => new KeyLocalizer<object>();

        public IStringLocalizer Create(string baseName, string location) => new KeyLocalizer<object>();
    }

    private sealed class KeyLocalizer<T> : IStringLocalizer<T>
    {
        public LocalizedString this[string name] => new(name, name, resourceNotFound: false);

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
