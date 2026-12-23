using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Search;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Pages.Search.Results;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Search.Results;

/// <summary>The search page model with a fake query (task WEB-043, convention W12 a).</summary>
public sealed class SearchModelTests
{
    private static readonly DateTime Observed = new(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc);

    private static readonly SearchResultReadModel[] Results =
    [
        Result(SearchDocumentType.Item, "AK-47 | Redline", "/cs2/items/ak-47-redline/", 14.25m),
        Result(SearchDocumentType.Item, "AWP | Redline", "/cs2/items/awp-redline/", null),
        Result(SearchDocumentType.Content, "Redline", "/glossary/redline/", null),
        Result(SearchDocumentType.Index, "VEI CS2 100", "/indexes/vei-cs2-100/", null),
    ];

    [Fact]
    public async Task One_query_gives_the_tabs_with_counts_and_the_rows()
    {
        var (model, query, result) = await GetAsync("?q=redline");

        Assert.IsType<PageResult>(result);
        Assert.Equal(1, query.Calls);
        Assert.Equal(["All 4", "Items 2", "Glossary 1"], model.Groups.Select(group => $"{group.Label} {group.Count}"));
        Assert.Equal("/search/?q=redline&type=items", model.Groups[1].Url);
        Assert.Equal(["Item", "Item", "Glossary", "Index"], model.Rows.Select(row => row.TypeLabel));
        Assert.Equal(14.25m, model.Rows[0].Price);
        Assert.Equal("Search: redline", model.Metadata.Title);
        Assert.Equal("noindex, nofollow", model.Metadata.RobotsDirectiveOverride);
    }

    [Fact]
    public async Task A_type_shows_only_that_type_and_keeps_the_counts()
    {
        var (model, _, _) = await GetAsync("?q=redline&type=glossary", type: "glossary");

        Assert.Equal("/glossary/redline/", Assert.Single(model.Rows).Url);
        Assert.Equal(4, model.Groups[0].Count);
    }

    [Fact]
    public async Task The_second_page_holds_the_rest_and_links_back()
    {
        var (model, _, _) = await GetAsync("?q=redline&page=2", pageSize: 3);

        Assert.Single(model.Rows);
        Assert.Equal(2, model.Pagination!.TotalPages);
        Assert.Equal("/search/?q=redline", model.Pagination.BaseUrl);
    }

    [Theory]
    [InlineData("?q=redline&type=knives", "knives")]
    [InlineData("?q=redline&type=cases", "cases")]
    [InlineData("?q=redline&page=2", null)]
    [InlineData("?q=redline&page=1", null)]
    [InlineData("?page=2", null)]
    public async Task An_unknown_or_empty_filter_or_page_is_not_found(string queryString, string? type)
    {
        var (_, _, result) = await GetAsync(queryString, type);

        Assert.IsType<NotFoundResult>(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("?q=a")]
    [InlineData("?q=%20%20")]
    public async Task A_missing_or_short_query_runs_no_query(string queryString)
    {
        var (model, query, result) = await GetAsync(queryString);

        Assert.IsType<PageResult>(result);
        Assert.Equal(0, query.Calls);
        Assert.Equal("Search", model.Metadata.Title);
    }

    [Fact]
    public async Task A_query_without_results_is_a_normal_page_without_tabs()
    {
        var (model, _, result) = await GetAsync("?q=nothing", results: []);

        Assert.IsType<PageResult>(result);
        Assert.Empty(model.Groups);
        Assert.Empty(model.Rows);
    }

    private static SearchResultReadModel Result(SearchDocumentType type, string title, string path, decimal? price) => new(
        type,
        1,
        title,
        path,
        null,
        "cs2",
        false,
        price is null ? null : new PriceReadModel(price.Value, "USD", null, null, Observed),
        null);

    [Fact]
    public async Task A_price_in_the_currency_of_a_game_is_never_shown_in_dollars()
    {
        var (model, _, _) = await GetAsync("?q=dragon bones", results: [Results[0] with { ReferencePrice = new PriceReadModel(1830m, "OSRSCOINS", null, null, Observed) }]);

        var row = Assert.Single(model.Rows);
        Assert.Null(row.Price);
        Assert.EndsWith(", 1,830 gp", row.TypeLabel, StringComparison.Ordinal);
    }

    private static async Task<(SearchModel Model, FakeSearchQuery Query, IActionResult Result)> GetAsync(
        string queryString,
        string? type = null,
        int pageSize = 20,
        SearchResultReadModel[]? results = null)
    {
        var services = new ServiceCollection().AddLogging().AddLocalization(options => options.ResourcesPath = "Resources").BuildServiceProvider();
        var query = new FakeSearchQuery(results ?? Results);
        var model = new SearchModel(
            query,
            services.GetRequiredService<IStringLocalizer<SearchModel>>(),
            Options.Create(new SearchPageOptions { PageSize = pageSize }),
            DisplayFormatterFactory.Create());
        var httpContext = new DefaultHttpContext { Request = { QueryString = new QueryString(queryString) } };
        model.PageContext = new PageContext
        {
            HttpContext = httpContext,
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };

        var result = await model.OnGetAsync(httpContext.Request.Query["q"], type, CancellationToken.None);
        return (model, query, result);
    }

    private sealed class FakeSearchQuery(SearchResultReadModel[] results) : ISearchQuery
    {
        public int Calls { get; private set; }

        public Task<SearchReadModel> GetAsync(
            string text,
            string? gameSlug,
            SearchDocumentType? documentType,
            int limit,
            CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(new SearchReadModel(text, results));
        }
    }
}
