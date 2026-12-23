using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using System.Text.Json.Nodes;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Pages.AllItems.List;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;

namespace VirtualEconomyIndex.Web.Tests.Pages.AllItems.List;

/// <summary>Fakes and builders of the all-items page tests; the pattern builder, the formatter and the localisers are the real ones.</summary>
internal static class AllItemsTestSupport
{
    public static readonly ServiceProvider Services = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddSingleton<IPagePatternBuilder, PagePatternBuilder>()
        .BuildServiceProvider();

    public static IStringLocalizer<T> Localizer<T>() => Services.GetRequiredService<IStringLocalizer<T>>();

    public static AllItemsPageGameReadModel Game { get; } = new(1, "cs2", "Counter-Strike 2", "CS2");

    public static DateTime ModifiedAtUtc { get; } = new(2026, 12, 20, 5, 0, 0, DateTimeKind.Utc);

    public static AllItemsPageItemReadModel Item(string name, string urlPath) => new(name, urlPath);

    public static AllItemsPageReadModel Page(
        int pageNumber,
        int pageCount,
        int totalCount,
        params AllItemsPageItemReadModel[] items) =>
        new(Game, pageNumber, pageCount, totalCount, items.Length == 0 ? null : ModifiedAtUtc, items);

    public static AllItemsModel CreateModel(IAllItemsPageQuery query, string queryString = "", int pageSize = 500)
    {
        var model = new AllItemsModel(
            query,
            Services.GetRequiredService<IPagePatternBuilder>(),
            new CanonicalPathBuilder(),
            new FakeItemListNodeBuilder(),
            DisplayFormatterFactory.Create(),
            Options.Create(new AllItemsListOptions { PageSize = pageSize }),
            Localizer<AllItemsModel>());
        model.PageContext = new PageContext
        {
            HttpContext = new DefaultHttpContext { Request = { QueryString = new QueryString(queryString.Length == 0 ? string.Empty : "?" + queryString) } },
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
        return model;
    }

    public sealed class FakeAllItemsPageQuery(AllItemsPageReadModel? page) : IAllItemsPageQuery
    {
        public List<(string GameSlug, int PageNumber)> Calls { get; } = [];

        public Task<AllItemsPageReadModel?> GetAsync(string gameSlug, int pageNumber, CancellationToken cancellationToken)
        {
            Calls.Add((gameSlug, pageNumber));
            return Task.FromResult(page);
        }
    }

    public sealed class FakeItemListNodeBuilder : IItemListNodeBuilder
    {
        public IReadOnlyList<JsonObject> Build(PageMetadata metadata, string listName, int totalItemCount, IReadOnlyList<ItemListEntry> shownEntries, int firstPosition = 1) =>
            [new JsonObject { ["@type"] = "ItemList", ["numberOfItems"] = totalItemCount, ["firstPosition"] = firstPosition }];
    }
}

/// <summary>Answers an empty page with the given count: all a page asks that only wants to know whether the list has items.</summary>
internal sealed class FixedAllItemsPageQuery(int totalCount) : IAllItemsPageQuery
{
    public Task<AllItemsPageReadModel?> GetAsync(string gameSlug, int pageNumber, CancellationToken cancellationToken) =>
        Task.FromResult<AllItemsPageReadModel?>(AllItemsTestSupport.Page(pageNumber, 1, totalCount));
}
