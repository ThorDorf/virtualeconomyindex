using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using VirtualEconomyIndex.Data.Queries.Catalogue;
using VirtualEconomyIndex.Data.Queries.Pricing;
using VirtualEconomyIndex.Domain.Pricing;
using VirtualEconomyIndex.Web.Hosting;
using VirtualEconomyIndex.Web.Pages.Items.Related;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;
using VirtualEconomyIndex.Web.Tests.Components.Formatting;
using static VirtualEconomyIndex.Web.Tests.Pages.Items.Variant.VariantTestSupport;

namespace VirtualEconomyIndex.Web.Tests.Pages.Items.Related;

public sealed class DataSummarySectionTests
{
    [Fact]
    public async Task It_tells_the_trend_the_marketplaces_and_the_range_of_the_named_variant_in_the_same_words_every_time()
    {
        var first = await BuildAsync(FullItem());
        var second = await BuildAsync(FullItem());

        Assert.NotNull(first);
        Assert.Equal("Data summary", first.Heading);
        Assert.Equal(3, first.Sentences.Count);
        Assert.Equal(first.Sentences, second!.Sentences);

        // $31.20 after a fall of 4.1 percent was $32.53.
        Assert.Contains("AK-47 | Redline (Field-Tested)", first.Sentences[0], StringComparison.Ordinal);
        Assert.Contains("$32.53", first.Sentences[0], StringComparison.Ordinal);
        Assert.Contains("$31.20", first.Sentences[0], StringComparison.Ordinal);
        Assert.Contains("Skinport", first.Sentences[1], StringComparison.Ordinal);
        Assert.Contains("Waxpeer", first.Sentences[1], StringComparison.Ordinal);
        Assert.Contains("$20.00", first.Sentences[2], StringComparison.Ordinal);
        Assert.Contains("$45.00", first.Sentences[2], StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_variant_page_gets_two_sentences()
    {
        var summary = await BuildAsync(FullItem(), isVariantPage: true);

        Assert.Equal(2, summary!.Sentences.Count);
    }

    [Fact]
    public async Task A_marketplace_whose_price_is_stale_is_not_called_the_cheapest_now()
    {
        var summary = await BuildAsync(
            FullItem(),
            rows: [Row("Waxpeer", 10m) with { Freshness = PriceFreshness.Stale }, Row("Skinport", 30m), Row("DMarket", 34m)]);

        Assert.DoesNotContain(summary!.Sentences, sentence => sentence.Contains("Waxpeer", StringComparison.Ordinal));
        Assert.Contains("DMarket", summary.Sentences[1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task When_the_headline_names_another_marketplace_no_marketplace_is_called_the_cheapest()
    {
        var summary = await BuildAsync(FullItem(), rows: [Row("Waxpeer", 3m), Row("Skinport", 30m)]);

        Assert.Equal(2, summary!.Sentences.Count);
        Assert.DoesNotContain(summary.Sentences, sentence => sentence.Contains("Waxpeer", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Without_a_current_listing_nothing_is_said_about_today_and_one_sentence_is_too_few()
    {
        var item = FullItem();
        var stale = item with { Variants = [.. item.Variants.Select(variant => variant with { LowestPrice = null })] };

        Assert.Null(await BuildAsync(stale));
    }

    private static ItemPageReadModel FullItem()
    {
        var item = StandardItem();
        return item with
        {
            Variants = [.. item.Variants.Select(variant => variant with { HistoryDays = 90, HistoryLowPrice = 20m, HistoryHighPrice = 45m })],
        };
    }

    private static async Task<DataSummaryModel?> BuildAsync(
        ItemPageReadModel item,
        bool isVariantPage = false,
        IReadOnlyList<MarketplaceComparisonRowReadModel>? rows = null)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["DescriptiveText:Item:FlatTrendPercent"] = "3",
            ["DescriptiveText:Item:MinimumCollectionItems"] = "5",
            ["DescriptiveText:Item:MinimumHistoryDays"] = "30",
        }).Build();
        await using var services = new ServiceCollection()
            .AddLogging()
            .AddLocalization(options => options.ResourcesPath = WebHostServiceCollectionExtensions.ResourcesPath)
            .AddDescriptiveTextItem(configuration)
            .AddSingleton(typeof(IDataSummaryBuilder<>), typeof(DataSummaryBuilder<>))
            .BuildServiceProvider();
        var section = new DataSummarySection(
            services.GetRequiredService<IDataSummaryBuilder<ItemSummaryFacts>>(),
            Options.Create(new ItemsRelatedOptions
            {
                MinimumSentences = 2,
                ItemMaximumSentences = 6,
                VariantMaximumSentences = 2,
            }),
            DisplayFormatterFactory.Create(),
            Localizer<DataSummarySection>());
        var context = Context(item, 2, isVariantPage) with
        {
            Comparison = new MarketplaceComparisonReadModel(2, rows ?? [Row("Waxpeer", 34m), Row("Skinport", 30m)]),
        };

        return (DataSummaryModel?)await section.BuildModelAsync(context, CancellationToken.None);
    }
}
