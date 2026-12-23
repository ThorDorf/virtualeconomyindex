using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Containers.Contents;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Containers.Contents;

/// <summary>Unit tests of the contents section (task WEB-028 step 2) with a fake read model.</summary>
public sealed class ContentsSectionTests : IDisposable
{
    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task The_rarest_tier_and_its_most_valuable_item_come_first()
    {
        var model = await BuildAsync(
            8,
            Tier("Mil-Spec", 0.7992m, Item("Cheap", 1m, 2m), Item("Dear", 3m, 9m)),
            Tier("Restricted", 0.1598m),
            Tier("Covert", 0.0064m, Item("Single", 5m, 5m)));

        Assert.Equal(["Covert", "Mil-Spec"], model!.Tiers.Select(tier => tier.Name));
        Assert.Equal("0.64% of openings", model.Tiers[0].ChanceText);
        Assert.Equal(5m, model.Tiers[0].Items[0].Price);
        Assert.Null(model.Tiers[0].Items[0].Note);
        Assert.Equal(["Dear", "Cheap"], model.Tiers[1].Items.Select(item => item.Name));
        Assert.Equal(3m, model.Tiers[1].Items[0].Price);
        Assert.Null(model.Tiers[1].Items[0].Note);
        Assert.Equal("/cs2/items/dear/", model.Tiers[1].Items[0].Url);
    }

    [Fact]
    public async Task The_chance_of_an_item_is_said_once_for_the_rarity_unless_the_items_differ()
    {
        var model = await BuildAsync(
            8,
            Tier("Mil-Spec", 0.8m, Item("First", 1m, 1m) with { ItemProbability = 0.4m }, Item("Second", 1m, 1m) with { ItemProbability = 0.4m }),
            Tier("Covert", 0.2m, Item("Third", 1m, 1m) with { ItemProbability = 0.15m }, Item("Fourth", 1m, 1m) with { ItemProbability = 0.05m }));

        Assert.Equal([null, "40.0% each"], model!.Tiers.Select(tier => tier.EachChanceText));
        Assert.All(model.Tiers[1].Items, item => Assert.Null(item.Note));
        Assert.Equal(["5.0% chance", "15.0% chance"], model.Tiers[0].Items.Select(item => item.Note));
    }

    [Fact]
    public async Task An_item_without_a_price_has_no_link_because_it_has_no_page()
    {
        var model = await BuildAsync(8, Tier("Covert", null, Item("Unpriced", null, null)));

        var item = Assert.Single(model!.Tiers[0].Items);
        Assert.Null(item.Url);
        Assert.Null(item.Price);
        Assert.Null(model.Tiers[0].ChanceText);
    }

    [Fact]
    public async Task Items_beyond_the_configured_number_wait_behind_a_link()
    {
        var model = await BuildAsync(1, Tier("Covert", null, Item("First", 2m, 2m), Item("Second", 1m, 1m)));

        Assert.Equal("First", Assert.Single(model!.Tiers[0].Items).Name);
        Assert.Equal("Second", Assert.Single(model.Tiers[0].MoreItems).Name);
    }

    [Fact]
    public async Task A_case_without_contents_has_no_section()
    {
        Assert.Null(await BuildAsync(8, Tier("Covert", 0.0064m)));
    }

    private async Task<ContentsModel?> BuildAsync(int shownPerRarity, params ContainerPageTierReadModel[] tiers)
    {
        var section = new ContentsSection(
            ActivatorUtilities.CreateInstance<ItemChanceFormatter>(factory.Services),
            factory.Services.GetRequiredService<IStringLocalizer<ContentsSection>>(),
            Options.Create(new CasePageOptions { ContentsShownPerRarity = shownPerRarity }));
        var container = new ContainerPageReadModel(
            new ContainerPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
            new ContainerPageContainerReadModel(5, ContainerType.Case, null, 9, "Kilowatt Case", "kilowatt-case", null, null, null, ItemStatus.Active),
            IndexState.Indexable,
            null,
            null,
            tiers,
            null,
            [],
            []);
        return (ContentsModel?)await section.BuildModelAsync(new CasePageContext(container, null, ChartRange.NinetyDays, null), CancellationToken.None);
    }

    private static ContainerPageTierReadModel Tier(string name, decimal? probability, params ContainerPageItemReadModel[] items) =>
        new(name, name, "#ffffff", probability, items);

    private static ContainerPageItemReadModel Item(string name, decimal? lowest, decimal? highest) =>
        new(1, name, name.ToLowerInvariant(), null, null, false, null, Price(lowest), Price(highest), []);

    private static PriceReadModel? Price(decimal? amount) =>
        amount is { } value ? new PriceReadModel(value, "USD", null, null, new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Utc)) : null;
}
