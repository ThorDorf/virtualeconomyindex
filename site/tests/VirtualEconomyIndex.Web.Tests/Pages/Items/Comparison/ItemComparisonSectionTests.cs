using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using VirtualEconomyIndex.Data.Queries;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Indexes;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Catalogue;
using VirtualEconomyIndex.Web.Components.ChartRendering;
using VirtualEconomyIndex.Web.Features.PublicData.ChartSeries;
using VirtualEconomyIndex.Web.Pages.Items.Comparison;
using VirtualEconomyIndex.Web.Pages.Tools.Shared;
using VirtualEconomyIndex.Web.Pages.Tools.WhatIfPurchase;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Comparison;

public sealed class ItemComparisonSectionTests
{
    private const int OwnVariant = 2;
    private const string PagePath = "/cs2/items/ak-47-redline/";

    private static readonly DateTimeOffset Now = new(2026, 12, 16, 14, 5, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    private readonly FakeHistory history = new()
    {
        [OwnVariant] = [100m, 100m, 100m, 100m, 100m, 105m, 112m],
        [11] = [200m, 200m, 200m, 200m, 200m, 190m, 170m],
        [12] = [10m, 10m, 10m, 10m, 10m, 10m, 11m],
        [13] = [5m, 5m, 5m, 5m, 5m, 5m, 5m],
    };

    private readonly FakeItems items = new()
    {
        ["ak-47-orbit"] = Partner("ak-47-orbit", "AK-47 | Orbit", 11),
        ["phoenix-case"] = Partner("phoenix-case", "Phoenix Case", 12, label: "Standard"),
        ["p90-trigon"] = Partner("p90-trigon", "P90 | Trigon", 13, isPageServed: false),
    };

    private List<IndexListEntryReadModel> indexes = [];

    [Fact]
    public async Task The_page_draws_the_first_choice_from_zero_percent_and_says_it_in_one_sentence()
    {
        var model = await BuildAsync();

        Assert.NotNull(model?.Chart);
        Assert.Equal("AK-47 | Redline rose 12.0% while AK-47 | Orbit fell 15.0%", model.Answer);
        Assert.Equal(["AK-47 | Redline, Field-Tested", "AK-47 | Orbit, Field-Tested"], model.Chart.Legend.Select(entry => entry.Name));
        Assert.Equal(["+12.0%", "−15.0%"], model.Chart.Legend.Select(entry => entry.ChangeText));
        Assert.Equal(["0 0 0 0 0 5 12", "0 0 0 0 0 -5 -15"], model.Chart.Legend.Select(entry => entry.Values));
        Assert.Equal([null, "/cs2/items/ak-47-orbit/"], model.Chart.Legend.Select(entry => entry.Url));
        Assert.Equal((Today.AddDays(-6), "7 days"), (model.Chart.FirstDay!.Value, model.Chart.PeriodText));
        Assert.Contains("0.0%", model.Chart.Rendering.ValueTicks.Select(tick => tick.Label));
        Assert.Equal("/cs2/tools/what-if-you-had-bought/?item=ak-47-redline.field-tested", model.WhatIfUrl);
    }

    [Fact]
    public async Task The_choices_are_a_related_item_the_case_an_index_and_more_related_items()
    {
        indexes = [Index("cs2-100", "VEI CS2 100", "cs2"), Index("mtg-100", "Magic 100", "mtg")];

        var model = await BuildAsync(range: ChartRange.ThirtyDays);

        Assert.Equal(["AK-47 | Orbit", "Phoenix Case", "VEI CS2 100", "P90 | Trigon"], model!.Choices.Select(choice => choice.Text));
        Assert.Equal([true, false, false, false], model.Choices.Select(choice => choice.IsCurrent));
        Assert.Equal(PagePath + "?range=30-days&compare=index.cs2-100#comparison", model.Choices[2].Url);
    }

    [Fact]
    public async Task An_index_is_drawn_like_an_item()
    {
        indexes = [Index("cs2-100", "VEI CS2 100", "cs2")];

        var model = await BuildAsync(compare: "index.cs2-100");

        Assert.Equal("AK-47 | Redline rose 12.0% and VEI CS2 100 rose 3.0%", model!.Answer);
        Assert.Equal("/indexes/cs2-100/", model.Chart!.Legend[1].Url);
        Assert.Equal(("VEI CS2 100", true), (model.Choices[0].Text, model.Choices[0].IsCurrent));
        Assert.Equal([1000m, 1030m], model.Choices[0].Line);
    }

    [Fact]
    public async Task An_index_with_too_few_days_is_no_choice_and_says_so_when_it_is_asked_for()
    {
        var index = Index("cs2-100", "VEI CS2 100", "cs2");
        indexes = [index with { Sparkline = [index.Sparkline[1]] }];

        var model = await BuildAsync(compare: "index.cs2-100");

        Assert.Equal("VEI CS2 100 has too few days of prices to compare yet.", model!.Answer);
        Assert.DoesNotContain((await BuildAsync())!.Choices, choice => choice.Text == "VEI CS2 100");
    }

    [Fact]
    public async Task Both_lines_start_on_the_first_day_they_share()
    {
        history[OwnVariant] = [90m, .. history[OwnVariant]];

        var model = await BuildAsync();

        Assert.Equal(["0 0 0 0 0 5 12", "0 0 0 0 0 -5 -15"], model!.Chart!.Legend.Select(entry => entry.Values));
        Assert.Equal(Today.AddDays(-6), model.Chart.FirstDay);
    }

    [Fact]
    public async Task An_asked_item_that_is_no_choice_becomes_one_and_an_unserved_page_is_not_linked()
    {
        items["awp-asiimov"] = Partner("awp-asiimov", "AWP | Asiimov", 13, isPageServed: false);

        var model = await BuildAsync(compare: "awp-asiimov");

        Assert.Equal(("AWP | Asiimov", true), (model!.Choices[0].Text, model.Choices[0].IsCurrent));
        Assert.Equal("AK-47 | Redline rose 12.0% and AWP | Asiimov stayed the same", model.Answer);
        Assert.Null(model.Chart!.Legend[1].Url);
    }

    [Theory]
    [InlineData("no-such-item")]
    [InlineData("ak-47-redline")]
    [InlineData("index.no-such-index")]
    public async Task What_cannot_be_compared_gets_an_answer_and_keeps_the_choices(string compare)
    {
        var model = await BuildAsync(compare: compare);

        Assert.Null(model!.Chart);
        Assert.Equal("There is no price for that one. Pick another.", model.Answer);
        Assert.Equal(3, model.Choices.Count);
        Assert.DoesNotContain(model.Choices, choice => choice.IsCurrent);
    }

    [Fact]
    public async Task An_asked_item_with_too_little_history_says_so()
    {
        history[11] = [50m];

        var model = await BuildAsync(compare: "ak-47-orbit");

        Assert.Null(model!.Chart);
        Assert.Equal("AK-47 | Orbit has too few days of prices to compare yet.", model.Answer);
    }

    [Fact]
    public async Task A_first_choice_that_cannot_be_drawn_gives_way_to_the_next()
    {
        history[11] = [];

        var model = await BuildAsync();

        Assert.Equal(["Phoenix Case", "P90 | Trigon"], model!.Choices.Select(choice => choice.Text));
        Assert.True(model.Choices[0].IsCurrent);
    }

    [Fact]
    public async Task Without_own_history_or_anything_to_compare_with_there_is_no_section()
    {
        items.Clear();
        Assert.Null(await BuildAsync());

        history[OwnVariant] = [100m];
        Assert.Null(await BuildAsync(compare: "ak-47-orbit"));
    }

    private async Task<ItemComparisonModel?> BuildAsync(string? compare = null, ChartRange range = ChartRange.NinetyDays)
    {
        var item = StandardItem() with
        {
            DefaultVariantIdentifier = OwnVariant,
            Containers = [new ItemPageContainerReadModel("Phoenix Case", "phoenix-case", ContainerType.Case, true, null, false, null)],
            RelatedItems = [Related(ItemPageRelatedItemGroup.SameCollection, "P90 | Trigon", "p90-trigon"), Related(ItemPageRelatedItemGroup.SameCategory, "AK-47 | Orbit", "ak-47-orbit")],
        };
        var section = new ItemComparisonSection(
            items,
            history,
            new FakeIndexes(indexes),
            new ToolCatalogue([new WhatIfPurchaseToolDescriptor("cs2")]),
            DisplayFormatterFactory.Create(),
            Localizer<ItemComparisonSection>(),
            Options.Create(new ItemComparisonOptions()),
            Options.Create(new ChartSeriesOptions { MaximumDays = 90 }),
            new FakeTimeProvider(Now));
        return (ItemComparisonModel?)await section.BuildModelAsync(Context(item, OwnVariant, isVariantPage: false) with { Compare = compare, Range = range }, CancellationToken.None);
    }

    private static ItemPageRelatedItemReadModel Related(ItemPageRelatedItemGroup group, string name, string slug) =>
        new(group, 1, name, slug, null, null, Price(5m), null, null);

    private static ComparisonItemReadModel Partner(string slug, string name, int variantIdentifier, string label = "Field-Tested", bool isPageServed = true) =>
        new(slug, name, null, variantIdentifier, "default", label, isPageServed);

    private static IndexListEntryReadModel Index(string slug, string name, string gameSlug) => new(
        1, slug, name, gameSlug, 1030m, Now.UtcDateTime, null, null, null, null,
        [new SparklinePointReadModel(Today.AddDays(-6), 1000m), new SparklinePointReadModel(Today, 1030m)]);

    /// <summary>The closes of each variant, the last one of today.</summary>
    private sealed class FakeHistory : Dictionary<int, decimal[]>, IPriceHistoryQuery
    {
        public Task<PriceHistoryReadModel?> GetAsync(int variantIdentifier, short? marketplaceIdentifier, DateTime fromUtc, DateTime toUtc, PriceHistoryGranularity granularity, CancellationToken cancellationToken)
        {
            var closes = this[variantIdentifier];
            return Task.FromResult<PriceHistoryReadModel?>(new PriceHistoryReadModel(
                variantIdentifier,
                marketplaceIdentifier,
                granularity,
                closes.Select((close, position) => new PriceHistoryPointReadModel(Now.UtcDateTime.Date.AddDays(position - closes.Length + 1), close, close, close, close, 1, false)).ToList()));
        }
    }

    private sealed class FakeItems : Dictionary<string, ComparisonItemReadModel>, IComparisonItemQuery
    {
        public Task<ComparisonItemReadModel?> GetAsync(short gameIdentifier, string itemSlug, CancellationToken cancellationToken) =>
            Task.FromResult(this.GetValueOrDefault(itemSlug));

        public Task<IReadOnlyList<ComparisonItemReadModel>> GetWithHistoryAsync(short gameIdentifier, IReadOnlyList<string> itemSlugs, DateOnly oldestDay, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<ComparisonItemReadModel>>(itemSlugs.Select(slug => this.GetValueOrDefault(slug)).OfType<ComparisonItemReadModel>().ToList());
    }

    private sealed class FakeIndexes(IReadOnlyList<IndexListEntryReadModel> entries) : IIndexListQuery
    {
        public Task<IndexListReadModel> GetAsync(CancellationToken cancellationToken) => Task.FromResult(new IndexListReadModel(entries));
    }
}
