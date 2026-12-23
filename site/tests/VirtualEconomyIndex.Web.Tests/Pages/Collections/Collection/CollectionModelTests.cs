using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.Layout;
using VirtualEconomyIndex.Web.Features.Images;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Pages.Collections.Collection;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Seo;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;
using VirtualEconomyIndex.Web.Seo.LinkModules;
using VirtualEconomyIndex.Web.Seo.Patterns;
using VirtualEconomyIndex.Web.Seo.StructuredData.ItemList;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using VirtualEconomyIndex.Web.Tests.Pages.Tools;
using static VirtualEconomyIndex.Web.Tests.Pages.Collections.Collection.CollectionTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Collections.Collection;

public sealed class CollectionModelTests
{
    private static readonly ServiceProvider Services = new ServiceCollection()
        .AddLogging()
        .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
        .AddSingleton<IPagePatternBuilder, PagePatternBuilder>()
        .AddSingleton(Options.Create(new GroupSummaryOptions { FlatTrendPercent = 3m }))
        .AddSingleton<ISentenceFamily<GroupSummaryFacts>, GroupSizeFamily>()
        .AddSingleton<ISentenceFamily<GroupSummaryFacts>, GroupRangeFamily>()
        .AddSingleton<IDataSummaryBuilder<GroupSummaryFacts>, DataSummaryBuilder<GroupSummaryFacts>>()
        .AddSingleton(Options.Create(new LinkModuleOptions
        {
            MinimumCandidates = 2,
            Maximums = new Dictionary<string, int> { ["Collection:SiblingCollections"] = 6 },
        }))
        .AddSingleton<AnchorTextRules>()
        .AddSingleton<ILinkModuleBuilder, LinkModuleBuilder>()
        .BuildServiceProvider();

    [Fact]
    public async Task An_unknown_collection_is_not_found()
    {
        var (model, _) = CreateModel(null);

        Assert.IsType<NotFoundResult>(await model.OnGetAsync("cs2", "no-such-collection", CancellationToken.None));
    }

    [Fact]
    public async Task A_hidden_collection_is_not_found()
    {
        var (model, _) = CreateModel(StandardPage(IndexState.Hidden));

        Assert.IsType<NotFoundResult>(await model.OnGetAsync("cs2", "the-kilowatt-collection", CancellationToken.None));
    }

    [Theory]
    [InlineData(IndexState.Indexable)]
    [InlineData(IndexState.NoIndex)]
    public async Task A_page_fills_the_metadata_and_keeps_its_index_state(IndexState state)
    {
        var (model, list) = CreateModel(StandardPage(state));

        var result = await model.OnGetAsync("cs2", "the-kilowatt-collection", CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Equal(state, model.Metadata.IndexState);
        Assert.Equal(CollectionPagePath, model.Metadata.CanonicalPath);
        Assert.StartsWith("The Kilowatt Collection", model.Metadata.Title, StringComparison.Ordinal);
        Assert.InRange(model.Metadata.Title.Length, 1, 60);
        Assert.InRange(model.Metadata.Description.Length, 120, 155);
        Assert.Contains("$8.00", model.Metadata.Description, StringComparison.Ordinal);
        Assert.Equal("The Kilowatt Collection", model.Heading);
        Assert.Equal(["Home", "Counter-Strike 2", "Collections", "The Kilowatt Collection"], model.Metadata.Breadcrumb.Select(entry => entry.Text));
        Assert.Equal(WebPageTypes.Collection, model.ViewData[LayoutViewDataKeys.PageType]);
        Assert.Equal(["catalogue:1", "game:1", "prices:1"], model.Metadata.CacheTags.Order());
        Assert.Equal(ObservedAtUtc, model.Metadata.ContentModifiedAtUtc);
        Assert.Equal(3, model.PricedItemCount);
        Assert.Equal(["Classified"], model.TradeUpPaths.Select(path => path.InputRarityName));
        Assert.Equal(4, list.Entries.Count);
        Assert.Equal("/cs2/items/covert-one/", list.Entries[0].Path);
        Assert.Equal(4, list.TotalItemCount);
        Assert.Equal(2, model.SummarySentences.Count);
        Assert.Equal("$110.00", model.Stage.Number);
        Assert.Equal("4 items, from $8.00 to $90.00. Released 6 Feb 2025.", model.Stage.Lead);
        Assert.Equal("Cost of one of each of the 3 items with a price, of 4", model.Stage.Note);
        Assert.Equal(["Item classified-one", "Item classified-two"], model.Tiers[1].Items.Select(item => item.Name));
        Assert.Equal("Wear 0.00 to 0.80", model.Tiers[0].Items[0].Note);
        Assert.Null(model.Tiers[0].Items[1].Url);
        var caseCard = Assert.Single(model.CaseCards);
        Assert.Equal("/cs2/cases/kilowatt-case/", caseCard.Url);
        Assert.Equal(0.9m, caseCard.Price);
        Assert.Equal("$0.80 inside on average", caseCard.Note);
    }

    [Fact]
    public async Task A_collection_without_prices_is_served_without_dates_paths_or_summary()
    {
        var (model, _) = CreateModel(Page(IndexState.NoIndex, Tier("Covert", Item(1, "a", null)), Tier("Classified", Item(2, "b", null))));

        var result = await model.OnGetAsync("cs2", "the-kilowatt-collection", CancellationToken.None);

        Assert.IsType<PageResult>(result);
        Assert.Null(model.DataUpdatedAtUtc);
        Assert.Empty(model.TradeUpPaths);
        Assert.Empty(model.SummarySentences);
    }

    [Fact]
    public async Task The_trade_up_calculator_is_linked_only_when_the_catalogue_has_it()
    {
        var (without, _) = CreateModel(StandardPage());
        var (with, _) = CreateModel(StandardPage(), tools: new FakeToolDescriptor("cs2", "trade-up-calculator"));

        await without.OnGetAsync("cs2", "the-kilowatt-collection", CancellationToken.None);
        await with.OnGetAsync("cs2", "the-kilowatt-collection", CancellationToken.None);

        Assert.Null(without.TradeUpCalculatorPath);
        Assert.Equal("/cs2/tools/trade-up-calculator/", with.TradeUpCalculatorPath);
    }

    [Fact]
    public async Task Sibling_collections_are_at_most_six_priced_ones_nearest_in_release_date()
    {
        var siblings = Enumerable.Range(1, 8)
            .Select(number => Sibling(100 + number, "sibling-" + number, new DateOnly(2025, 2, 6).AddDays(-number)))
            .Append(Sibling(5, "the-kilowatt-collection", new DateOnly(2025, 2, 6)))
            .Append(Sibling(200, "unpriced", new DateOnly(2025, 2, 6), totalValue: null))
            .Reverse()
            .ToArray();
        var (model, _) = CreateModel(StandardPage(), siblings);

        await model.OnGetAsync("cs2", "the-kilowatt-collection", CancellationToken.None);

        Assert.Equal(
            Enumerable.Range(1, 6).Select(number => "/cs2/collections/sibling-" + number + "/"),
            model.SiblingCollections!.Entries.Select(entry => entry.Path));
    }

    private static (CollectionModel Model, FakeItemListNodeBuilder ItemList) CreateModel(
        CollectionPageReadModel? page,
        CollectionListCollectionReadModel[]? siblings = null,
        IToolDescriptor? tools = null)
    {
        var itemList = new FakeItemListNodeBuilder();
        var model = new CollectionModel(
            new FakeCollectionPageQuery(page),
            new FakeCollectionListQuery(siblings ?? []),
            Services.GetRequiredService<IPagePatternBuilder>(),
            itemList,
            Services.GetRequiredService<IDataSummaryBuilder<GroupSummaryFacts>>(),
            Services.GetRequiredService<ILinkModuleBuilder>(),
            new FakeContainerListQuery(),
            new NeutralPictureColour(),
            new ToolCatalogue(tools is null ? [] : [tools]),
            DisplayFormatterFactory.Create(),
            Services.GetRequiredService<IStringLocalizer<CollectionModel>>(),
            Options.Create(new CollectionPageOptions()));
        model.PageContext = new PageContext
        {
            HttpContext = new DefaultHttpContext(),
            ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary()),
        };
        return (model, itemList);
    }

    private sealed class NeutralPictureColour : IItemPictureColour
    {
        public int? GetHueStep(string? imageSourceUrl) => null;

        public bool HasClearColour(string? imageSourceUrl) => false;

        public bool IsFramed(string? imageSourceUrl) => false;

        public int? GetHueStep(string? imageSourceUrl, string gameSlug) => null;
    }

    private sealed class FakeItemListNodeBuilder : IItemListNodeBuilder
    {
        public IReadOnlyList<ItemListEntry> Entries { get; private set; } = [];

        public int TotalItemCount { get; private set; }

        public IReadOnlyList<JsonObject> Build(PageMetadata metadata, string listName, int totalItemCount, IReadOnlyList<ItemListEntry> shownEntries, int firstPosition = 1)
        {
            Entries = shownEntries;
            TotalItemCount = totalItemCount;
            return [];
        }
    }
}
