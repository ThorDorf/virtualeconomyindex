using VirtualEconomyIndex.Web.Tests.Components.TradingCard;
using VirtualEconomyIndex.Web.Tests.Pages.Items.Variant;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Formatting;
using VirtualEconomyIndex.Web.Pages.ColourWalls;
using VirtualEconomyIndex.Web.Pages.ItemLists.List;
using VirtualEconomyIndex.Web.Seo.IndexStates;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.QueryParameters;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using VirtualEconomyIndex.Web.Tests.Hosting;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Tests.Pages.Games.Hub;

namespace VirtualEconomyIndex.Web.Tests.Pages.ItemLists.List;

/// <summary>Unit tests of the item list page models (task WEB-019, convention W12 a) with a fake query.</summary>
public sealed class ItemListPageModelTests : IDisposable
{
    private const string BarePath = "/cs2/rifles/ak-47/";
    private static readonly DateTime ObservedAtUtc = new(2027, 1, 1, 11, 55, 0, DateTimeKind.Utc);

    private readonly HostingWebApplicationFactory factory = new();
    private readonly IServiceScope scope;
    private readonly FakeItemListQuery query = new();
    private readonly FakeIndexStates indexStates = new();

    public ItemListPageModelTests()
    {
        scope = factory.Services.CreateScope();
        query.Items.AddRange([Item("Redline", 30m), Item("Slate", 3m), Item("Vulcan", 110m)]);
    }

    public void Dispose()
    {
        scope.Dispose();
        factory.Dispose();
    }

    [Theory]
    [InlineData("Umbreon VMAX 215/203 Evolving Skies", "Evolving Skies", "Umbreon VMAX 215/203")]
    [InlineData("AK-47 | Redline", "AK-47", "AK-47 | Redline")]
    [InlineData("Yew logs", null, "Yew logs")]
    public void ATileLeavesOutTheNameOfItsPageAtTheEndOfAnItemName(string itemName, string? categoryName, string expected) =>
        Assert.Equal(expected, ItemListPageModelBase.TileNameOf(itemName, categoryName));

    [Fact]
    public async Task A_weapon_list_has_its_title_description_canonical_and_structured_data()
    {
        var (model, result) = await GetWeaponAsync(string.Empty);

        Assert.IsType<PageResult>(result);
        Assert.Equal("AK-47 skins and prices", model.Body.Heading);
        Assert.Contains("AK-47", model.Metadata.Title, StringComparison.Ordinal);
        Assert.Contains("$3.00", model.Metadata.Description, StringComparison.Ordinal);
        Assert.Contains("$110.00", model.Metadata.Description, StringComparison.Ordinal);
        Assert.Equal(BarePath, model.Metadata.CanonicalPath);
        Assert.Equal(IndexState.Indexable, model.Metadata.IndexState);
        Assert.Equal(2, model.Metadata.StructuredData.Count);
        Assert.Contains("catalogue:1", model.Metadata.CacheTags);
        Assert.Equal(ObservedAtUtc, model.Metadata.ContentModifiedAtUtc);
        Assert.Equal(new[] { null, "/cs2/rifles/", "/cs2/", "/" }.Length, model.Metadata.Breadcrumb.Count);
        Assert.Null(model.Metadata.Breadcrumb[^1].Path);
        Assert.Equal("/cs2/rifles/", model.Body.ParentListPath);
        Assert.Equal(ItemListSort.MarketCapitalisationDescending, query.LastSort);
    }

    [Theory]
    [InlineData("?sort=price&direction=ascending", ItemListSort.PriceAscending)]
    [InlineData("?sort=price&direction=descending", ItemListSort.PriceDescending)]
    [InlineData("?sort=change-7-days", ItemListSort.Change7DaysDescending)]
    [InlineData("?sort=name&direction=ascending", ItemListSort.NameAscending)]
    [InlineData("?columns=all&utm_source=x&unknown=1", ItemListSort.MarketCapitalisationDescending)]
    public async Task A_sort_reaches_the_query_and_the_canonical_stays_bare(string queryString, ItemListSort expected)
    {
        var (model, result) = await GetWeaponAsync(queryString);

        Assert.IsType<PageResult>(result);
        Assert.Equal(expected, query.LastSort);
        Assert.Equal(BarePath, model.Metadata.CanonicalPath);
    }

    [Fact]
    public async Task The_filters_reach_the_query_and_a_filtered_view_keeps_its_canonical()
    {
        var (model, result) = await GetWeaponAsync("?rarity=rarity_ancient_weapon&exterior=field-tested&price-from=1.50&price-to=200&sort=price");

        Assert.IsType<PageResult>(result);
        Assert.Equal(new ItemListFilter("rarity_ancient_weapon", 1.50m, 200m) { VariantSlug = "field-tested" }, query.LastFilter);
        Assert.Equal(BarePath, model.Metadata.CanonicalPath);
        Assert.Contains("price-from=1.50", model.Body.Pagination.BaseUrl, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Empty_values_of_a_submitted_form_are_no_filter()
    {
        var (model, result) = await GetWeaponAsync("?rarity=&price-from=&price-to=");

        Assert.IsType<PageResult>(result);
        Assert.False(model.Body.Request.IsFiltered);
        Assert.Equal(new ItemListFilter(null, null, null), query.LastFilter);
    }

    [Theory]
    [InlineData("?sort=volume")]
    [InlineData("?sort=name&direction=descending")]
    [InlineData("?direction=ascending")]
    [InlineData("?columns=some")]
    [InlineData("?rarity=gold")]
    [InlineData("?exterior=polished")]
    [InlineData("?exterior=factory-new")]
    [InlineData("?price-from=-1")]
    [InlineData("?price-to=abc")]
    [InlineData("?price-to=1&price-to=2")]
    [InlineData("?price-to=10000000000000000000000000")]
    [InlineData("?page=1")]
    [InlineData("?page=abc")]
    [InlineData("?page=99")]
    [InlineData("?page=2147483647")]
    public async Task A_parameter_outside_its_allowed_set_or_beyond_the_last_page_is_not_found(string queryString)
    {
        var (_, result) = await GetWeaponAsync(queryString);

        Assert.IsType<NotFoundResult>(result);
    }

    [Fact]
    public async Task Page_two_is_self_canonical_with_the_page_suffix_and_shows_the_rows_after_the_first_fifty()
    {
        query.Items.Clear();
        query.Items.AddRange(Enumerable.Range(1, 60).Select(number => Item($"Finish {number:00}", number)));

        var (model, result) = await GetWeaponAsync("?page=2");

        Assert.IsType<PageResult>(result);
        Assert.Equal(BarePath + "?page=2", model.Metadata.CanonicalPath);
        Assert.Contains("Page 2", model.Metadata.Title, StringComparison.Ordinal);
        Assert.Equal(10, model.Body.Rows.Count);
        Assert.Equal("AK-47 | Finish 51", model.Body.Rows[0].Name);
        Assert.Equal(2, model.Body.Pagination.TotalPages);
    }

    [Fact]
    public async Task A_list_longer_than_one_read_tells_no_price_range_and_pages_from_the_next_read()
    {
        query.Items.Clear();
        query.Items.AddRange(Enumerable.Range(1, 620).Select(number => Item($"Finish {number:000}", number)));

        var (model, result) = await GetWeaponAsync("?page=12");

        Assert.IsType<PageResult>(result);
        Assert.Equal(2, query.LastPage!.PageNumber);
        Assert.Equal("AK-47 | Finish 551", model.Body.Rows[0].Name);
        Assert.StartsWith("Prices of all 620 AK-47 skins, with", model.Metadata.Description, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_filter_without_a_match_is_not_found_and_a_list_without_items_is_shown_empty()
    {
        query.Items.Clear();

        var (_, filtered) = await GetWeaponAsync("?price-to=1");
        var (model, unfiltered) = await GetWeaponAsync(string.Empty);

        Assert.IsType<NotFoundResult>(filtered);
        Assert.IsType<PageResult>(unfiltered);
        Assert.Empty(model.Body.Rows);
        Assert.Empty(model.Metadata.Description);
    }

    [Fact]
    public async Task Items_without_a_price_give_no_range_and_no_data_updated_time()
    {
        query.Items.Clear();
        query.Items.Add(Item("Redline", null));

        var (model, result) = await GetWeaponAsync(string.Empty);

        Assert.IsType<PageResult>(result);
        Assert.Empty(model.Metadata.Description);
        Assert.Null(model.Body.Stage.UpdatedAt);
    }

    [Fact]
    public async Task The_item_that_moved_most_opens_the_unfiltered_first_page()
    {
        query.Items.Clear();
        query.Items.Add(Item("Redline", 30m) with { ImageSourceUrl = "redline", ChangePercent24Hours = 3m });
        query.Items.Add(Item("Slate", 2m) with { ImageSourceUrl = "slate", ChangePercent24Hours = -8m });
        query.Items.Add(Item("Vulcan", 100m) with { ImageSourceUrl = null, ChangePercent24Hours = 20m });

        var (model, _) = await GetWeaponAsync(string.Empty);
        var (filtered, _) = await GetWeaponAsync("?price-from=1");

        Assert.Equal("slate", model.Body.Stage.ImageKey);
        Assert.Equal(-8m, model.Body.Stage.ChangePercent);
        Assert.Equal("$2.00", model.Body.Stage.Number);
        Assert.Equal("/cs2/items/ak-47-slate/", model.Body.Stage.ActionUrl);

        // A filtered list tells no change, but its first item still gives the page a face.
        Assert.Equal("redline", filtered.Body.Stage.ImageKey);
        Assert.Null(filtered.Body.Stage.Number);
    }

    [Fact]
    public async Task A_list_without_pictures_shows_price_lines_and_still_opens_with_its_largest_move()
    {
        query.Items.Clear();
        query.Items.Add(Item("Redline", 30m) with { ChangePercent24Hours = 3m, ChangePercent30Days = 12m });
        query.Items.Add(Item("Slate", 2m) with { ChangePercent24Hours = -8m });

        var (model, _) = await GetWeaponAsync(string.Empty);

        Assert.Null(model.Body.Stage.ImageKey);
        Assert.Equal("$2.00", model.Body.Stage.Number);
        Assert.Equal(["AK-47 | Redline", "AK-47 | Slate"], model.Body.GraphTiles.Select(tile => tile.Name));
        Assert.Equal(12m, model.Body.GraphTiles[0].ChangePercent);
        Assert.Equal("Change in 30 days", model.Body.CardPeriod);
    }

    [Fact]
    public async Task A_game_without_these_rarities_offers_no_rarity_filter()
    {
        var model = new CategoryListModel(CreateServices());
        Prepare(model, string.Empty);

        await model.OnGetAsync("mtg", "creatures", CancellationToken.None);

        Assert.DoesNotContain(model.Body.FilterBar.Chips, row => row.Label == "Rarity");
    }

    [Fact]
    public async Task A_price_source_that_is_not_a_shop_has_no_listings_column()
    {
        query.GameSlug = "mtg";
        var model = new CategoryListModel(CreateServices());
        Prepare(model, string.Empty);

        await model.OnGetAsync("mtg", "creatures", CancellationToken.None);

        Assert.DoesNotContain(model.Body.Columns, column => column.Key == "listings");
    }

    [Fact]
    public async Task An_unknown_category_is_not_found()
    {
        query.Unknown = true;

        var (_, result) = await GetWeaponAsync(string.Empty);

        Assert.IsType<NotFoundResult>(result);
    }

    [Theory]
    [InlineData(IndexState.NoIndex, true)]
    [InlineData(IndexState.Hidden, false)]
    public async Task The_index_state_of_the_path_decides(IndexState state, bool served)
    {
        indexStates.States[BarePath] = state;

        var (model, result) = await GetWeaponAsync(string.Empty);

        Assert.Equal(served, result is PageResult);
        if (served)
        {
            Assert.Equal(state, model.Metadata.IndexState);
        }
    }

    [Theory]
    [InlineData("rifles/ak-47", "AK-47", "AK-47 Skins", "Skins", "AK-47 skins")]
    [InlineData("knives", "Knives", "Knife Skins", "Skins", "Knife skins")]
    [InlineData("stickers", "Stickers", "Stickers", "Stickers", "Stickers")]
    [InlineData("music-kits", "Music kits", "Music Kits", "Music Kits", "Music kits")]
    public void A_group_that_holds_no_skins_is_not_called_skins(string path, string name, string listName, string unitName, string sentenceStart)
    {
        var names = ItemListNames.For(scope.ServiceProvider.GetRequiredService<IStringLocalizer<ItemListText>>(), path, name);

        Assert.Equal((listName, unitName, sentenceStart), (names.ListName, names.UnitName, names.SentenceStart));
    }

    [Fact]
    public async Task A_category_list_asks_for_the_category_path()
    {
        var model = new CategoryListModel(CreateServices());
        Prepare(model, string.Empty);

        await model.OnGetAsync("cs2", "rifles", CancellationToken.None);

        Assert.Equal("rifles", query.LastCategoryPath);
    }

    [Fact]
    public async Task A_list_in_the_currency_of_a_game_has_no_listings_no_rarity_and_no_skins()
    {
        var model = new CategoryListModel(CreateServices(new FixedPageCurrency()));
        Prepare(model, string.Empty);

        await model.OnGetAsync("cs2", "rifles", CancellationToken.None);

        Assert.Equal(["name", "price", "change-24-hours", "change-7-days", "change-30-days", "trend"], model.Body.Columns.Select(column => column.Key));
        Assert.Equal("3 items, priced from 3 gp to 110 gp.", model.Body.Stage.Lead);
        Assert.DoesNotContain("skin", model.Metadata.Title + model.Metadata.Description + model.Body.Heading, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("rifles", "rifles/ak-47,rifles/m4a4,rifles/awp")]
    [InlineData("rifles/m4a4", "rifles/awp,rifles/ak-47")]
    [InlineData("stickers", "rifles")]
    public void A_list_leads_to_the_groups_inside_it_or_to_those_behind_it(string categoryPath, string expected)
    {
        var candidates = ItemListNeighbours.Candidates(Categories, categoryPath);

        Assert.Equal(expected.Split(','), candidates.Select(category => category.Path));
    }

    [Fact]
    public async Task A_neighbour_shows_its_picture_and_top_price_and_one_without_a_picture_or_a_page_is_left_out()
    {
        var pictured = await CreateNeighbours([Item("Redline", 30m) with { ImageSourceUrl = "redline" }], DisplayFormatterFactory.Create()).BuildAsync("cs2", "rifles", CancellationToken.None);
        var plain = await CreateNeighbours([Item("Redline", 30m)], DisplayFormatterFactory.Create()).BuildAsync("cs2", "rifles", CancellationToken.None);

        Assert.Equal(["/cs2/rifles/ak-47/", "/cs2/rifles/m4a4/"], pictured.Select(neighbour => neighbour.Path));
        Assert.Equal(("AK-47", "Up to $30.00", "redline"), (pictured[0].Name, pictured[0].TopPriceText, pictured[0].ImageKey));
        Assert.Empty(plain);
    }

    [Fact]
    public async Task Only_choices_with_results_are_links_and_the_chosen_one_takes_itself_away()
    {
        query.Items.Add(Item("Elite Build", 1m) with { RarityName = "Mil-Spec Grade" });

        var (model, _) = await GetWeaponAsync("?rarity=rarity_ancient_weapon&price-from=2");

        var rarities = Assert.Single(model.Body.FilterBar.Chips, row => row.Label == "Rarity").Chips;
        Assert.Equal(["Mil-Spec", "Covert"], rarities.Select(chip => chip.Text));
        Assert.Null(rarities[0].Url);
        Assert.True(rarities[1].IsCurrent);
        Assert.Equal(BarePath + "?price-from=2#list", rarities[1].Url);
        Assert.Equal(BarePath + "#list", model.Body.FilterBar.ClearUrl);

        // Only the field-tested ones exist here, and one wear is no choice.
        Assert.DoesNotContain(model.Body.FilterBar.Chips, row => row.Label == "Wear");
    }

    [Fact]
    public async Task The_price_slider_counts_every_item_and_keeps_the_chosen_ends()
    {
        var (model, _) = await GetWeaponAsync("?price-from=5");

        var price = model.Body.FilterBar.Price!;
        Assert.Equal(3, price.Bars.Sum());
        Assert.Equal("5", price.Stops[price.FromIndex].Value);
        Assert.Equal(price.Stops.Count - 1, price.ToIndex);
        Assert.Equal("$5.00 and over", price.ChosenText);
        Assert.Equal(BarePath + "#list", price.BaseUrl);
        Assert.Equal("Any price", price.Bands[0].Text);
    }

    [Theory]
    [InlineData("0.03", "7000", "0.02", "10000")]
    [InlineData("3", "110", "3", "150")]
    [InlineData("1", "10", "1", "10")]
    public void The_stops_of_the_slider_enclose_every_price(string lowest, string highest, string first, string last)
    {
        static decimal Number(string value) => decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        var stops = ItemListFilterBarBuilder.StopsOf(Number(lowest), Number(highest));

        Assert.Equal((Number(first), Number(last)), (stops.Min, stops.Max));
        Assert.InRange(stops.Count, 7, 40);
    }

    private static ItemListItemReadModel Item(string finish, decimal? price) => new(
        "AK-47 | " + finish,
        "ak-47-" + finish.ToLowerInvariant().Replace(' ', '-'),
        null,
        null,
        "Covert",
        "#eb4b4b",
        price is { } amount ? new PriceReadModel(amount, "USD", null, null, ObservedAtUtc) : null,
        1m,
        -2m,
        null,
        2,
        10,
        price * 10 ?? 0m,
        []);

    private static IReadOnlyList<GameHubCategoryReadModel> Categories =>
    [
        new("rifles", "Rifles", 3, 1),
        new("rifles/ak-47", "AK-47", 1, 2),
        new("rifles/m4a4", "M4A4", 1, 2),
        new("rifles/awp", "AWP", 1, 2),
        new("rifles/famas", "FAMAS", 0, 2),
        new("stickers", "Stickers", 0, 1),
    ];

    private ItemListNeighbours CreateNeighbours(IReadOnlyList<ItemListItemReadModel> items, IDisplayFormatter formatter)
    {
        var itemQuery = new FakeItemListQuery();
        itemQuery.Items.AddRange(items);
        var hub = new GameHubReadModel(new GameHubGameReadModel(1, "cs2", "Counter-Strike 2"), Categories, [], [], [], [], [], []);
        return new ItemListNeighbours(
            new FakeGameHubQuery(hub),
            itemQuery,
            new FixedIndexStates("/cs2/rifles/awp/"),
            TradingCardFactoryFixture.Create(),
            new FakeItemPictureColour(),
            formatter,
            scope.ServiceProvider.GetRequiredService<IStringLocalizer<ItemListText>>(),
            scope.ServiceProvider.GetRequiredService<IOptions<ItemListOptions>>());
    }

    private ItemListPageServices CreateServices(IPageCurrency? pageCurrency = null)
    {
        var provider = scope.ServiceProvider;
        var text = provider.GetRequiredService<IStringLocalizer<ItemListText>>();
        var formatter = DisplayFormatterFactory.Create(pageCurrency: pageCurrency);
        return new ItemListPageServices(
            query,
            provider.GetServices<IItemListFilterDefinition>(),
            indexStates,
            provider.GetRequiredService<IPagePatternBuilder>(),
            provider.GetRequiredService<ICanonicalPathBuilder>(),
            provider.GetRequiredService<IItemListNodeBuilder>(),
            new ItemListFilterBarBuilder(new FakeItemListRowQuery(query), indexStates, formatter, text, provider.GetRequiredService<IOptions<ItemListOptions>>()),
            CreateNeighbours(query.Items, formatter),
            formatter,
            new FakeItemPictureColour(),
            provider.GetRequiredService<ColourWallReader>(),
            TradingCardFactoryFixture.Create(),
            text,
            provider.GetRequiredService<IOptions<ItemListOptions>>(),
            Options.Create(new ItemPageOptions()));
    }

    private void Prepare(ItemListPageModelBase model, string queryString)
    {
        var httpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        httpContext.Request.QueryString = new QueryString(queryString);
        model.PageContext = new PageContext
        {
            HttpContext = httpContext,
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
    }

    private async Task<(WeaponListModel Model, IActionResult Result)> GetWeaponAsync(string queryString)
    {
        var model = new WeaponListModel(CreateServices());
        Prepare(model, queryString);
        var result = await model.OnGetAsync("cs2", "rifles", "ak-47", CancellationToken.None);
        return (model, result);
    }

    private sealed class FakeItemListQuery : IItemListQuery
    {
        public List<ItemListItemReadModel> Items { get; } = [];

        public string GameSlug { get; set; } = "cs2";

        public bool Unknown { get; set; }

        public string? LastCategoryPath { get; private set; }

        public ItemListFilter? LastFilter { get; private set; }

        public ItemListSort LastSort { get; private set; }

        public PagedRequest? LastPage { get; private set; }

        public Task<ItemListReadModel?> GetAsync(
            string gameSlug,
            string? categoryPath,
            ItemListFilter filter,
            ItemListSort sort,
            PagedRequest page,
            CancellationToken cancellationToken)
        {
            (LastCategoryPath, LastFilter, LastSort, LastPage) = (categoryPath, filter, sort, page);
            ItemListReadModel? result = Unknown
                ? null
                : new ItemListReadModel(
                    new ItemListGameReadModel(1, GameSlug, "Counter-Strike 2", "CS2"),
                    new ItemListCategoryReadModel("rifles/ak-47", "AK-47"),
                    [new("Counter-Strike 2", "/cs2/"), new("Rifles", "/cs2/rifles/"), new("AK-47", BarePath)],
                    Items.Skip(page.Offset).Take(page.PageSize).ToList(),
                    Items.Count);
            return Task.FromResult(result);
        }
    }

    /// <summary>The same items as the list query, all of them sold field-tested only.</summary>
    private sealed class FakeItemListRowQuery(FakeItemListQuery list) : IItemListRowQuery
    {
        public Task<IReadOnlyList<ItemListRowReadModel>> GetAsync(string gameSlug, string categoryPath, IReadOnlyList<string> variantSlugs, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ItemListRowReadModel>>(list.Items
                .Select((item, index) => new ItemListRowReadModel(
                    index,
                    item.Name,
                    "rifles/ak-47",
                    "AK-47",
                    item.RarityName == "Covert"
                        ? new ItemListRarityReadModel("rarity_ancient_weapon", "Covert", "#eb4b4b", 6)
                        : new ItemListRarityReadModel("rarity_rare_weapon", item.RarityName!, "#4b69ff", 3),
                    item.ReferencePrice?.Amount,
                    new Dictionary<string, decimal?> { ["field-tested"] = item.ReferencePrice?.Amount }))
                .ToList());

        public Task<IReadOnlyList<ItemListGroupReadModel>> GetGroupsAsync(string gameSlug, int maximumCount, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ItemListGroupReadModel>>([]);

        public Task<IReadOnlyDictionary<int, string>> GetPicturesAsync(IReadOnlyCollection<int> itemIdentifiers, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<int, string>>(new Dictionary<int, string>());
    }

    private sealed class FakeIndexStates : IPageIndexStateResolver
    {
        public Dictionary<string, IndexState> States { get; } = new(StringComparer.Ordinal);

        public Task<IndexState> ResolveAsync(string urlPath, CancellationToken cancellationToken) =>
            Task.FromResult(States.GetValueOrDefault(urlPath, IndexState.Indexable));
    }
}
