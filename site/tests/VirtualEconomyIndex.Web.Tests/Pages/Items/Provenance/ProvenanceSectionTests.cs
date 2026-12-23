using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Calculators.MarketplaceProfit;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Pages.Containers.Contents;
using VirtualEconomyIndex.Web.Pages.Items.Provenance;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.Shared.MarketplaceFees;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using VirtualEconomyIndex.Web.Tests.Pages.Tools;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Provenance;

/// <summary>Unit tests of the parts of task WEB-022 with a fake read model.</summary>
public sealed class ProvenanceSectionTests
{
    private const string MethodologyPath = "/methodology/case-expected-value/";

    [Fact]
    public void The_wear_bar_has_five_parts_and_fills_only_the_wear_the_skin_can_have()
    {
        var model = WearRangeModel.From(ItemWithFloats(0.1m, 0.7m).Item.AttributesJson, Exterior.FieldTested)!;

        Assert.Equal(("0.10", "0.70"), (model.MinimumText, model.MaximumText));
        Assert.Equal(["Factory New", "Minimal Wear", "Field-Tested", "Well-Worn", "Battle-Scarred"], model.Parts.Select(part => part.Name));
        Assert.Equal([0m, 5m, 23m, 7m, 25m], model.Parts.Select(part => part.ReachedPercent));
        Assert.Equal("Field-Tested", Assert.Single(model.Parts, part => part.IsShown).Name);
    }

    [Fact]
    public void An_item_without_a_float_range_has_no_wear_bar()
    {
        Assert.Null(WearRangeModel.From(StandardItem().Item.AttributesJson, null));
        Assert.Null(WearRangeModel.From(ItemWithFloats(null, null).Item.AttributesJson, null));
        Assert.Null(WearRangeModel.From(ItemWithFloats(0.7m, 0.1m).Item.AttributesJson, null));
    }

    [Fact]
    public async Task Cases_and_collections_are_listed_and_only_a_served_page_is_linked()
    {
        var item = StandardItem() with
        {
            Containers =
            [
                new ItemPageContainerReadModel("Phoenix Case", "phoenix-case", ContainerType.Case, true, "Classified", false, 0.0107m) { ImageSourceUrl = "case-picture" },
                new ItemPageContainerReadModel("Hidden Capsule", "hidden-capsule", ContainerType.Capsule, false, null, false, null),
            ],
            Collections = [new ItemPageCollectionReadModel("The Phoenix Collection", "the-phoenix-collection", true)],
        };

        var model = await BuildFoundInAsync(item);

        Assert.Equal(
            [
                new ContainedInCard("Phoenix Case", "/cs2/cases/phoenix-case/", "1.1% chance", "case-picture"),
                new ContainedInCard("Hidden Capsule", null, "Capsule", null),
                new ContainedInCard("The Phoenix Collection", "/cs2/collections/the-phoenix-collection/", "Collection", null),
            ],
            model!.Cards);
        Assert.Equal(MethodologyPath, model.MethodologyPath);
    }

    [Fact]
    public async Task Without_a_probability_there_is_no_methodology_link_and_without_a_source_no_section()
    {
        var item = StandardItem() with { Collections = [new ItemPageCollectionReadModel("The Phoenix Collection", "the-phoenix-collection", false)] };

        var model = await BuildFoundInAsync(item);
        Assert.Null(model!.MethodologyPath);
        Assert.Null(Assert.Single(model.Cards).Path);

        Assert.Null(await BuildFoundInAsync(StandardItem()));
    }

    [Theory]
    [InlineData(ContainerType.Case)]
    [InlineData(ContainerType.Capsule)]
    [InlineData(ContainerType.Package)]
    [InlineData(ContainerType.Terminal)]
    public void Every_kind_of_container_has_a_name(ContainerType containerType) =>
        Assert.False(Localizer<ContainedInSection>()[containerType.ToString()].ResourceNotFound);

    [Fact]
    public async Task An_index_that_counts_the_item_is_one_card_with_its_largest_weight()
    {
        var item = StandardItem() with
        {
            IndexMemberships =
            [
                new ItemPageIndexMembershipReadModel("cs2-100", "VEI CS2 100", true, 2, 0.05m),
                new ItemPageIndexMembershipReadModel("cs2-100", "VEI CS2 100", true, 3, 0.01m),
                new ItemPageIndexMembershipReadModel("hidden", "Hidden Index", false, 99, 0.001m),
            ],
        };

        var model = await BuildFoundInAsync(item);

        Assert.Equal(
            [
                new ContainedInCard("VEI CS2 100", "/indexes/cs2-100/", "5.0% of the index", null, IsIndex: true),
                new ContainedInCard("Hidden Index", null, "0.10% of the index", null, IsIndex: true),
            ],
            model!.Cards);
    }

    [Fact]
    public async Task What_remains_of_a_sale_is_shown_for_steam_and_the_marketplaces_that_have_the_item_the_most_first()
    {
        var model = await BuildSellingAsync(StandardItem(), "steam-tool", "item-tool");

        Assert.Equal("Sell it for $31.20 and keep", model!.Heading);
        Assert.Equal(["CSFloat", "Steam Community Market"], model.Lines.Select(line => line.MarketplaceName));
        Assert.Equal(["$30.58", "$27.14"], model.Lines.Select(line => line.ProceedsText));
        Assert.Equal(["/cs2/tools/item-tool/?item=ak-47-redline", "/cs2/tools/steam-tool/?amount=31.20"], model.Lines.Select(line => line.Path));
        Assert.Equal([null, "Stays in your Steam Wallet"], model.Lines.Select(line => line.Note));
    }

    [Fact]
    public async Task Without_a_current_price_or_a_second_marketplace_nothing_is_said_about_selling()
    {
        var item = StandardItem();
        Assert.Null(await BuildSellingAsync(item, "steam-tool"));
        Assert.Null(await BuildSellingAsync(item with { Variants = item.Variants.Select(variant => variant with { LowestPrice = null }).ToList() }, "steam-tool", "item-tool"));
    }

    private static ItemPageReadModel ItemWithFloats(decimal? minimum, decimal? maximum)
    {
        var item = StandardItem();
        return item with
        {
            Item = item.Item with { AttributesJson = GameAttributeSerializer.Serialize(new CounterStrike2ItemAttributes("AK-47", "Redline", minimum, maximum)) },
        };
    }

    private static ContainedInSection ContainedIn() => new(
        new ItemChanceFormatter(DisplayFormatterFactory.Create(), Localizer<ItemChanceFormatter>()),
        DisplayFormatterFactory.Create(),
        Options.Create(new ItemsProvenanceOptions { ProbabilityMethodologyPath = MethodologyPath }),
        Localizer<ContainedInSection>());

    private static async Task<SellingModel?> BuildSellingAsync(ItemPageReadModel item, params string[] registeredSlugs)
    {
        var section = new SellingSection(
            new ToolCatalogue(registeredSlugs.Select(slug => new FakeToolDescriptor("cs2", slug))),
            new FakeFeeProvider(),
            DisplayFormatterFactory.Create(),
            Localizer<SellingSection>(),
            Options.Create(new SteamMarketFeeOptions { SteamFeePercent = 5m, PublisherFeePercent = 10m }),
            Options.Create(new ItemsProvenanceOptions
            {
                SteamTool = new ItemToolLinkOptions { Slug = "steam-tool", QueryFormat = "?amount={price}" },
                MarketplaceTool = new ItemToolLinkOptions { Slug = "item-tool", QueryFormat = "?item={item}" },
            }));
        var context = Context(item, 2, isVariantPage: false) with
        {
            Comparison = new MarketplaceComparisonReadModel(2, [Row("CSFloat", 31m), Row("Skinport", 32m)]),
        };
        return (SellingModel?)await section.BuildModelAsync(context, CancellationToken.None);
    }

    /// <summary>CSFloat and Steam are confirmed, Skinport is not, and nobody sells the item on White.market.</summary>
    private sealed class FakeFeeProvider : IToolMarketplaceFeeProvider
    {
        public IReadOnlyList<ToolMarketplaceFee> GetAll() =>
        [
            Fee("CSFloat", MarketplaceFeeModel.Percentage, 2m, true),
            Fee("Skinport", MarketplaceFeeModel.Percentage, null, false),
            Fee("Steam Community Market", MarketplaceFeeModel.SteamExact, 15m, true),
            Fee("White.market", MarketplaceFeeModel.Percentage, 5m, true),
        ];

        public ToolMarketplaceFee? FindBySlug(string slug) => GetAll().FirstOrDefault(fee => fee.Slug == slug);

        private static ToolMarketplaceFee Fee(string name, MarketplaceFeeModel feeModel, decimal? sellerFeePercent, bool isConfirmed) =>
            new(name, name, name.ToLowerInvariant().Replace(' ', '-'), new MarketplaceFeeSchedule(feeModel, null, sellerFeePercent, null, null), null, null, isConfirmed);
    }

    private static async Task<ContainedInModel?> BuildFoundInAsync(ItemPageReadModel item) =>
        (ContainedInModel?)await ContainedIn().BuildModelAsync(Context(item, 2, isVariantPage: false), CancellationToken.None);
}
