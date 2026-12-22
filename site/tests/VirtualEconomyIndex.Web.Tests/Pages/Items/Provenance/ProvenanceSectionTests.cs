using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.RarityBadge;
using VirtualEconomyIndex.Web.Pages.Containers.Contents;
using VirtualEconomyIndex.Web.Pages.Items.Item;
using VirtualEconomyIndex.Web.Pages.Items.Provenance;
using VirtualEconomyIndex.Web.Pages.Support;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using VirtualEconomyIndex.Web.Tests.Pages.Tools;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Provenance;

/// <summary>Unit tests of the four sections of task WEB-022 with a fake read model.</summary>
public sealed class ProvenanceSectionTests
{
    private const string MethodologyPath = "/methodology/case-expected-value/";

    [Fact]
    public async Task The_wear_range_has_two_decimals_and_only_the_exteriors_inside_it()
    {
        var model = await BuildAsync<WearRangeModel>(new WearRangeSection(), ItemWithFloats(0.1m, 0.7m));

        Assert.Equal("0.10", model!.MinimumText);
        Assert.Equal("0.70", model.MaximumText);
        Assert.Equal("Minimal Wear, Field-Tested, Well-Worn, Battle-Scarred", model.ExteriorsText);
    }

    [Fact]
    public async Task An_item_without_a_float_range_has_no_wear_range()
    {
        Assert.Null(await BuildAsync<WearRangeModel>(new WearRangeSection(), StandardItem()));
        Assert.Null(await BuildAsync<WearRangeModel>(new WearRangeSection(), ItemWithFloats(null, null)));
        Assert.Null(await BuildAsync<WearRangeModel>(new WearRangeSection(), ItemWithFloats(0.7m, 0.1m)));
    }

    [Fact]
    public async Task Cases_and_collections_are_listed_and_only_a_served_page_is_linked()
    {
        var item = StandardItem() with
        {
            Containers =
            [
                new ItemPageContainerReadModel("Phoenix Case", "phoenix-case", ContainerType.Case, true, "Classified", false, 0.0107m),
                new ItemPageContainerReadModel("Hidden Capsule", "hidden-capsule", ContainerType.Capsule, false, null, false, null),
            ],
            Collections = [new ItemPageCollectionReadModel("The Phoenix Collection", "the-phoenix-collection", true)],
        };

        var model = await BuildAsync<ContainedInModel>(ContainedIn(), item);

        Assert.Equal(
            [
                new ContainedInRow("Phoenix Case", "/cs2/cases/phoenix-case/", "Case", "Classified", RarityGrade.Classified, "1.1%"),
                new ContainedInRow("Hidden Capsule", null, "Capsule", null, null, null),
                new ContainedInRow("The Phoenix Collection", "/cs2/collections/the-phoenix-collection/", "Collection", "Classified", RarityGrade.Classified, null),
            ],
            model!.Rows);
        Assert.Equal(MethodologyPath, model.MethodologyPath);
    }

    [Fact]
    public async Task Without_a_probability_there_is_no_methodology_link_and_without_a_source_no_section()
    {
        var item = StandardItem() with { Collections = [new ItemPageCollectionReadModel("The Phoenix Collection", "the-phoenix-collection", false)] };

        var model = await BuildAsync<ContainedInModel>(ContainedIn(), item);
        Assert.Null(model!.MethodologyPath);
        Assert.Null(Assert.Single(model.Rows).Path);

        Assert.Null(await BuildAsync<ContainedInModel>(ContainedIn(), StandardItem()));
    }

    [Theory]
    [InlineData(ContainerType.Case)]
    [InlineData(ContainerType.Capsule)]
    [InlineData(ContainerType.Package)]
    [InlineData(ContainerType.Terminal)]
    public void Every_kind_of_container_has_a_name(ContainerType containerType) =>
        Assert.False(Localizer<ContainedInSection>()[containerType.ToString()].ResourceNotFound);

    [Fact]
    public async Task Index_membership_names_the_variant_and_its_weight()
    {
        var item = StandardItem() with
        {
            IndexMemberships =
            [
                new ItemPageIndexMembershipReadModel("cs2-100", "VEI CS2 100", true, 2, 0.05m),
                new ItemPageIndexMembershipReadModel("hidden", "Hidden Index", false, 99, 0.001m),
            ],
        };
        var section = new IndexMembershipSection(DisplayFormatterFactory.Create());

        var model = await BuildAsync<IndexMembershipModel>(section, item);

        Assert.Equal(
            [
                new IndexMembershipRow("VEI CS2 100", "/indexes/cs2-100/", "Field-Tested", "5.0%"),
                new IndexMembershipRow("Hidden Index", null, null, "0.10%"),
            ],
            model!.Rows);
        Assert.Null(await BuildAsync<IndexMembershipModel>(section, StandardItem()));
    }

    [Fact]
    public async Task Only_registered_tools_are_linked_and_they_are_filled_in_with_the_item()
    {
        var model = await BuildAsync<ItemToolsModel>(Tools("fee-tool", "item-tool"), StandardItem());

        Assert.Equal(
            ["/cs2/tools/fee-tool/?amount=31.20", "/cs2/tools/item-tool/?item=ak-47-redline"],
            model!.Links.Select(link => link.Url));
        Assert.Null(await BuildAsync<ItemToolsModel>(Tools(), StandardItem()));
    }

    [Fact]
    public async Task A_tool_that_needs_a_price_opens_empty_when_the_item_has_none()
    {
        var item = StandardItem();
        item = item with { Variants = item.Variants.Select(variant => variant with { ReferencePrice = null }).ToList() };

        var model = await BuildAsync<ItemToolsModel>(Tools("fee-tool"), item);

        Assert.Equal("/cs2/tools/fee-tool/", Assert.Single(model!.Links).Url);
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
        Options.Create(new ItemsProvenanceOptions { ProbabilityMethodologyPath = MethodologyPath }),
        Localizer<ContainedInSection>());

    private static ItemToolsSection Tools(params string[] registeredSlugs) => new(
        new ToolCatalogue(registeredSlugs.Select(slug => new FakeToolDescriptor("cs2", slug))),
        (IStringLocalizerFactory)Services.GetService(typeof(IStringLocalizerFactory))!,
        DisplayFormatterFactory.Create(),
        Options.Create(new ItemsProvenanceOptions
        {
            Tools =
            [
                new ItemToolLinkOptions { Slug = "fee-tool", QueryFormat = "?amount={price}" },
                new ItemToolLinkOptions { Slug = "item-tool", QueryFormat = "?item={item}" },
            ],
        }));

    private static async Task<TModel?> BuildAsync<TModel>(IPageSection<ItemPageContext> section, ItemPageReadModel item)
        where TModel : class =>
        (TModel?)await section.BuildModelAsync(Context(item, 2, isVariantPage: false), CancellationToken.None);
}
