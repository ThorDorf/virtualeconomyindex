using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Domain.Site;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Pages.Containers.Case;
using VirtualEconomyIndex.Web.Pages.Containers.Contents;
using VirtualEconomyIndex.Web.Tests.Hosting;

namespace VirtualEconomyIndex.Web.Tests.Pages.Containers.Contents;

/// <summary>Unit tests of the expected value section (task WEB-028 step 1) with a fake read model.</summary>
public sealed class ExpectedValueSectionTests : IDisposable
{
    private static readonly DateTime CalculatedAtUtc = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);

    private readonly HostingWebApplicationFactory factory = new();

    public void Dispose() => factory.Dispose();

    [Fact]
    public async Task The_cost_adds_up_and_the_return_compares_the_average_with_the_cost()
    {
        var model = await BuildAsync(Valuation(expectedValue: 2.03m, cost: 2.90m), keyPrice: 2.50m, Tier("Mil-Spec", 1m, Item(1, "Only", 2.03m)));

        Assert.Equal("$0.40", model!.CasePriceText);
        Assert.Equal("$2.50", model.KeyPriceText);
        Assert.Equal("$2.90", model.CostText);
        Assert.Equal("$2.03", model.ExpectedValueText);
        Assert.Equal("−30.0%", model.ReturnText);
        Assert.Equal("0.00%", model.ChanceOfProfitText);
    }

    [Fact]
    public async Task A_case_without_a_key_costs_only_the_case()
    {
        var model = await BuildAsync(Valuation(1m, 2m), keyPrice: null, Tier("Mil-Spec", 1m, Item(1, "Only", 1m)));

        Assert.Equal("$2.00", model!.CasePriceText);
        Assert.Equal("No key needed", model.KeyPriceText);
    }

    [Fact]
    public async Task Each_item_shows_its_chance_and_what_it_adds_the_largest_first()
    {
        var model = await BuildAsync(
            Valuation(1.9m, 2.90m),
            keyPrice: 2.50m,
            Tier("Mil-Spec", 0.9m, Item(1, "Cheap", 1m), Item(2, "Dear", 3m)),
            Tier("Covert", 0.1m, Item(3, "Rare", 10m)));

        var items = model!.Items;
        Assert.Equal(["Dear", "Rare", "Cheap"], items.Select(item => item.Name));
        Assert.Equal("45.0%", items[0].ChanceText);
        Assert.Equal(1.35m, items[0].Contribution);
        Assert.Equal("/cs2/items/dear/", items[0].Path);
        Assert.Equal(100m, items.Sum(item => item.ContributionPercent)!.Value, 6);

        // Only "Dear" and "Rare" are worth more than the $2.90 one opening costs.
        Assert.Equal("55.0%", model.ChanceOfProfitText);
    }

    [Fact]
    public async Task An_item_without_a_price_comes_last_without_a_link()
    {
        var priced = Enumerable.Range(1, 19).Select(number => Item(number, "Priced " + number, 1m));
        var model = await BuildAsync(Valuation(1m, 2.90m), 2.50m, Tier("Mil-Spec", 1m, [.. priced, Item(20, "Unpriced", null)]));

        var item = model!.Items[^1];
        Assert.Equal("Unpriced", item.Name);
        Assert.Null(item.Path);
        Assert.Null(item.Contribution);
    }

    [Fact]
    public async Task With_too_few_prices_now_the_stored_figures_stay_without_a_chance_or_items()
    {
        var model = await BuildAsync(Valuation(1m, 2.90m), 2.50m, Tier("Mil-Spec", 1m, Item(1, "Priced", 1m), Item(2, "Unpriced", null)));

        Assert.Empty(model!.Items);
        Assert.Empty(model.ChanceOfProfitText);
        Assert.Equal("$1.00", model.ExpectedValueText);
    }

    [Fact]
    public async Task The_page_says_how_much_is_priced_and_which_rarity_has_the_fewest_prices()
    {
        var common = Tier("Mil-Spec", 0.9974m, Item(1, "Common", 1m));
        var incomplete = await BuildAsync(
            Valuation(1m, 2.90m) with { PricedContentShare = 0.99961m },
            2.50m,
            common,
            Tier("Rare Special Item", 0.0026m, Item(2, "First knife", 100m), Item(3, "Second knife", 90m), Item(4, "Unpriced knife", null)));
        var complete = await BuildAsync(Valuation(1m, 2.90m), 2.50m, common);

        Assert.Equal("The prices we have cover 99.9% of openings. The rarity with the fewest prices is Rare Special Item, at 66.6%.", incomplete!.CoverageText);
        Assert.Equal("The prices we have cover 100.0% of openings.", complete!.CoverageText);
    }

    [Fact]
    public async Task A_case_without_a_valuation_has_no_section() =>
        Assert.Null(await BuildAsync(null, 2.50m, Tier("Mil-Spec", 1m, Item(1, "Only", 1m))));

    [Theory]
    [InlineData("0.0000433", "Under 0.01%")]
    [InlineData("0.0001", "0.01%")]
    [InlineData("0", "0.00%")]
    [InlineData("0.0799", "8.0%")]
    public void A_small_chance_is_never_printed_as_zero(string probability, string expected)
    {
        var chanceFormatter = ActivatorUtilities.CreateInstance<ItemChanceFormatter>(factory.Services);

        Assert.Equal(expected, chanceFormatter.Format(decimal.Parse(probability, System.Globalization.CultureInfo.InvariantCulture)));
    }

    private async Task<ExpectedValueModel?> BuildAsync(ContainerPageValuationReadModel? valuation, decimal? keyPrice, params ContainerPageTierReadModel[] tiers)
    {
        var section = ActivatorUtilities.CreateInstance<ExpectedValueSection>(
            factory.Services,
            ActivatorUtilities.CreateInstance<ItemChanceFormatter>(factory.Services),
            ActivatorUtilities.CreateInstance<PricedCoverageText>(factory.Services));
        var container = new ContainerPageReadModel(
            new ContainerPageGameReadModel(1, "cs2", "Counter-Strike 2", "CS2"),
            new ContainerPageContainerReadModel(
                5,
                ContainerType.Case,
                GameAttributeSerializer.Serialize(new CounterStrike2ContainerAttributes(0.10m, keyPrice is not null)),
                9,
                "Kilowatt Case",
                "kilowatt-case",
                null,
                null,
                null,
                ItemStatus.Active),
            IndexState.Indexable,
            null,
            keyPrice is null ? null : new ContainerPageKeyReadModel("Kilowatt Case Key", "kilowatt-case-key", Price(keyPrice)),
            tiers,
            valuation,
            [],
            []);
        return (ExpectedValueModel?)await section.BuildModelAsync(new CasePageContext(container, null, ChartRange.NinetyDays, null), CancellationToken.None);
    }

    private static ContainerPageValuationReadModel Valuation(decimal expectedValue, decimal cost) =>
        new(expectedValue, cost, Math.Round(expectedValue / cost, 4), 1m, CalculatedAtUtc);

    private static ContainerPageTierReadModel Tier(string name, decimal probability, params ContainerPageItemReadModel[] items) =>
        new(name, name, "#ffffff", probability, items.Select(item => item with { ItemProbability = probability / items.Length }).ToList());

    private static ContainerPageItemReadModel Item(int identifier, string name, decimal? price) => new(
        identifier,
        name,
        name.ToLowerInvariant(),
        null,
        null,
        false,
        null,
        Price(price),
        Price(price),
        [new ContainerPageVariantReadModel(identifier, "Standard", GameAttributeSerializer.Serialize(new CounterStrike2VariantAttributes(null, false, false)), price)]);

    private static PriceReadModel? Price(decimal? amount) =>
        amount is { } value ? new PriceReadModel(value, "USD", null, null, CalculatedAtUtc) : null;
}
