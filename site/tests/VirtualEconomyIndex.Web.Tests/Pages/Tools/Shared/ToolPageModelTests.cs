using VirtualEconomyIndex.Web.Tests.Pages.Methodology.Pages;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;

namespace VirtualEconomyIndex.Web.Tests.Pages.Tools;

public sealed class ToolPageModelTests
{
    [Fact]
    public async Task A_known_tool_gets_the_bare_canonical_path_robots_breadcrumb_and_cache_tag()
    {
        var model = CreateModel("cs2", "sample-tool");
        model.PageContext = new PageContext { HttpContext = new DefaultHttpContext { Request = { QueryString = new QueryString("?amount=5&mode=x") } } };

        var result = await model.PrepareAsync();

        Assert.Null(result);
        Assert.Equal("/cs2/tools/sample-tool/", model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(["prices:7"], model.Metadata.CacheTags.ToList());
        Assert.Equal(
            [("BreadcrumbHome", "/"), ("Counter-Strike 2", "/cs2/"), ("BreadcrumbTools", "/cs2/tools/"), ("Title", null)],
            model.Metadata.Breadcrumb.Select(entry => (entry.Text, entry.Path)).ToList());
    }

    [Fact]
    public void The_synchronous_form_gives_the_same_result()
    {
        var model = CreateModel("cs2", "sample-tool");

        var result = model.Prepare();

        Assert.Null(result);
        Assert.Equal("/cs2/tools/sample-tool/", model.Metadata.CanonicalPath);
    }

    [Theory]
    [InlineData("cs2", "unknown-tool")]
    [InlineData("rust", "sample-tool")]
    public async Task An_unknown_game_or_tool_is_not_found(string gameSlug, string toolSlug)
    {
        var model = CreateModel(gameSlug, toolSlug);

        var result = await model.PrepareAsync();

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task A_tool_of_a_game_that_is_not_released_is_not_found()
    {
        var model = CreateModel("cs2", "sample-tool", releasedGames: []);

        var result = await model.PrepareAsync();

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public void Field_errors_are_collected_with_their_messages()
    {
        var model = CreateModel("cs2", "sample-tool");
        Assert.False(model.HasFieldErrors);

        model.AddError("amount", "AmountInvalid");

        Assert.True(model.HasFieldErrors);
        Assert.Equal("AmountInvalid", model.FieldErrors["amount"]);
    }

    private static TestToolPageModel CreateModel(string gameSlug, string toolSlug, IReadOnlyList<GameListEntryReadModel>? releasedGames = null)
    {
        var games = releasedGames ?? [new GameListEntryReadModel(7, "cs2", "Counter-Strike 2", "CS2", 10)];
        var context = new ToolPageContext(
            new ToolCatalogue([new FakeToolDescriptor("cs2", "sample-tool")]),
            new FakeGameListQuery(games),
            new KeyLocalizerFactory(),
            new KeyLocalizer<ToolShared>(),
            new MethodologyTestSupport.FakeWebPageNodeBuilder());
        return new TestToolPageModel(context) { GameSlug = gameSlug, RequestedToolSlug = toolSlug };
    }

    private sealed class TestToolPageModel(ToolPageContext context) : ToolPageModel(context)
    {
        public string RequestedToolSlug { get; init; } = string.Empty;

        public override string ToolSlug => RequestedToolSlug;

        public Task<IActionResult?> PrepareAsync() => PrepareToolPageAsync(CancellationToken.None);

        public IActionResult? Prepare() => PrepareToolPage();

        public void AddError(string fieldName, string resourceKey) => AddFieldError(fieldName, resourceKey);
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
        public LocalizedString this[string name] => new(name, name, resourceNotFound: typeof(T) == typeof(object));

        public LocalizedString this[string name, params object[] arguments] => this[name];

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }
}
