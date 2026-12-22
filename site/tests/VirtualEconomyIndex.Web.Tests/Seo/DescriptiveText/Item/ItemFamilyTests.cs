using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Item;
using VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Item;

public sealed partial class ItemFamilyTests
{
    private const double MaximumPhrasingShare = 0.40;
    private const int SampleSize = 500;

    /// <summary>Tokens that carry a number the site computed; each phrasing must contain at least one.</summary>
    private static readonly HashSet<string> NumericTokens = new(StringComparer.Ordinal)
    {
        "percent", "from", "to", "low", "high", "count", "multiple", "median", "units", "top", "days",
    };

    private static readonly string[] ForbiddenWords =
    [
        "should", "will", "buy", "sell", "invest", "expect", "forecast", "predict", "likely", "recommend", "best", "worst", "cheap ",
    ];

    public static TheoryData<string> FamilyKeys() =>
        new(ItemFamilyFactory.CreateFamilies().Select(family => family.Key));

    private static ISentenceFamily<ItemSummaryFacts> Family(string key) =>
        ItemFamilyFactory.CreateFamilies().Single(family => family.Key == key);

    [Fact]
    public void TheConfigurationFragmentHoldsTheDefaults()
    {
        Assert.Equal(3m, ItemFamilyFactory.Options.FlatTrendPercent);
        Assert.Equal(5, ItemFamilyFactory.Options.MinimumCollectionItems);
        Assert.Equal(30, ItemFamilyFactory.Options.MinimumHistoryDays);
    }

    [Fact]
    public void OrdersAreInStepsOfTen()
    {
        var orders = ItemFamilyFactory.CreateFamilies().Select(family => family.Order).ToList();
        Assert.Equal([10, 20, 30, 40, 50, 60], orders);
    }

    [Theory]
    [MemberData(nameof(FamilyKeys))]
    public void NoPhrasingIsUsedOnMoreThanFortyPercentOfPages(string key)
    {
        var random = new Random(20261216);
        var identifiers = Enumerable.Range(0, SampleSize).Select(_ => random.NextInt64(1, long.MaxValue)).ToList();

        var share = PhrasingDistribution.MaximumShare(Family(key), identifiers);

        Assert.True(share <= MaximumPhrasingShare, $"{key}: one phrasing receives {share:P1} of pages.");
    }

    [Theory]
    [MemberData(nameof(FamilyKeys))]
    public void EveryFamilyHasFourPhrasingsWithANumericTokenAndNoAdvice(string key)
    {
        var family = Family(key);
        var phrasings = ItemFamilyFactory.ReadPhrasings(family);

        Assert.Equal(4, phrasings.Count);
        Assert.Equal(4, phrasings.Distinct(StringComparer.Ordinal).Count());
        foreach (var phrasing in phrasings)
        {
            var tokens = TokenPattern().Matches(phrasing).Select(match => match.Groups[1].Value).ToList();
            Assert.Contains(tokens, token => NumericTokens.Contains(token));
            foreach (var word in ForbiddenWords)
            {
                Assert.DoesNotContain(word, phrasing, StringComparison.OrdinalIgnoreCase);
            }
        }
    }

    [Theory]
    [MemberData(nameof(FamilyKeys))]
    public void EveryPhrasingRendersWithCompleteFacts(string key)
    {
        var facts = ItemFamilyFactory.CompleteFacts();
        var family = Family(key);
        if (!family.Applies(facts))
        {
            facts = facts with { ThirtyDayChangePercent = 1.2m };
        }

        Assert.True(family.Applies(facts));
        var values = family.GetValues(facts);
        foreach (var phrasing in ItemFamilyFactory.ReadPhrasings(family))
        {
            Assert.NotNull(SentenceRenderer.Render(phrasing, values));
        }
    }

    [Fact]
    public void FactsWithOnlyNamesGiveZeroSentences()
    {
        using var provider = ItemFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();
        var builder = scope.ServiceProvider.GetRequiredService<IDataSummaryBuilder<ItemSummaryFacts>>();

        var summary = builder.Build(1, new ItemSummaryFacts("AK-47 | Redline", MarketplaceCount: 4), 3, 6);

        Assert.Empty(summary.Sentences);
        Assert.False(summary.MeetsMinimum);
    }

    [Fact]
    public void CompleteFactsGiveFiveSentences()
    {
        using var provider = ItemFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();
        var builder = scope.ServiceProvider.GetRequiredService<IDataSummaryBuilder<ItemSummaryFacts>>();

        var first = builder.Build(1234, ItemFamilyFactory.CompleteFacts(), 3, 6);
        var second = builder.Build(1234, ItemFamilyFactory.CompleteFacts(), 3, 6);

        Assert.Equal(5, first.Sentences.Count);
        Assert.True(first.MeetsMinimum);
        Assert.Equal(first.Sentences, second.Sentences);
        Assert.All(first.Sentences, sentence => Assert.Matches(@"\d", sentence));
    }

    [Fact]
    public void FlatFactsGiveFiveSentencesWithTheFlatFamily()
    {
        using var provider = ItemFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();
        var builder = scope.ServiceProvider.GetRequiredService<IDataSummaryBuilder<ItemSummaryFacts>>();

        var summary = builder.Build(77, ItemFamilyFactory.CompleteFacts() with { ThirtyDayChangePercent = -1.2m }, 3, 6);

        Assert.Equal(5, summary.Sentences.Count);
    }

    [Theory]
    [InlineData(-50.0)]
    [InlineData(-3.01)]
    [InlineData(-3.0)]
    [InlineData(-0.5)]
    [InlineData(0.0)]
    [InlineData(3.0)]
    [InlineData(3.01)]
    [InlineData(80.0)]
    public void TrendAndFlatTrendNeverBothApply(double change)
    {
        var facts = ItemFamilyFactory.CompleteFacts() with { ThirtyDayChangePercent = (decimal)change };

        var trend = Family("ItemTrend").Applies(facts);
        var flat = Family("ItemFlatTrend").Applies(facts);

        Assert.True(trend ^ flat);
    }

    [Fact]
    public void TrendNamesTheDirection()
    {
        var family = Family("ItemTrend");
        var risen = family.GetValues(ItemFamilyFactory.CompleteFacts());
        var fallen = family.GetValues(ItemFamilyFactory.CompleteFacts() with { ThirtyDayChangePercent = -8.0m });

        Assert.Equal("risen", risen["direction"]);
        Assert.Equal("fallen", fallen["direction"]);
        Assert.Equal("8.0", fallen["percent"]);
    }

    [Fact]
    public void CheapestMarketplaceNeedsTwoMarketplacesAndARealGap()
    {
        var family = Family("ItemCheapestMarketplace");
        var facts = ItemFamilyFactory.CompleteFacts();

        Assert.True(family.Applies(facts));
        Assert.False(family.Applies(facts with { MarketplaceCount = 1 }));
        Assert.False(family.Applies(facts with { HighestPrice = facts.LowestPrice }));
        Assert.False(family.Applies(facts with { LowestPrice = null }));
        Assert.Equal("21.2", family.GetValues(facts)["percent"]);
    }

    [Fact]
    public void PositionNeedsEnoughCollectionItemsAndNamesTheRank()
    {
        var family = Family("ItemPositionInCollection");
        var facts = ItemFamilyFactory.CompleteFacts();

        Assert.True(family.Applies(facts));
        Assert.False(family.Applies(facts with { CollectionPricedItemCount = 4 }));
        Assert.False(family.Applies(facts with { RankInCollection = 13 }));
        Assert.False(family.Applies(facts with { CollectionMedianPrice = null }));
        Assert.Equal("3rd most expensive", family.GetValues(facts)["rankPhrase"]);
        Assert.Equal("most expensive", family.GetValues(facts with { RankInCollection = 1 })["rankPhrase"]);
        Assert.Equal("2.5", family.GetValues(facts)["multiple"]);
    }

    [Fact]
    public void LiquidityNeedsBothVolumeNumbers()
    {
        var family = Family("ItemLiquidity");
        var facts = ItemFamilyFactory.CompleteFacts();

        Assert.True(family.Applies(facts));
        Assert.False(family.Applies(facts with { UnitsSoldSevenDays = null }));
        Assert.False(family.Applies(facts with { VolumeTopPercent = null }));
        Assert.Equal("1,250", family.GetValues(facts)["units"]);
    }

    [Fact]
    public void HistoryRangeNeedsTheMinimumDays()
    {
        var family = Family("ItemHistoryRange");
        var facts = ItemFamilyFactory.CompleteFacts();

        Assert.True(family.Applies(facts with { HistoryDays = 30 }));
        Assert.False(family.Applies(facts with { HistoryDays = 29 }));
        Assert.False(family.Applies(facts with { HistoryLowPrice = null }));
        Assert.Equal(
            "Across 90 days of stored history the daily reference price has ranged from $36.10 to $49.80.",
            SentenceRenderer.Render(ItemFamilyFactory.ReadPhrasings(family)[0], family.GetValues(facts)));
    }

    [Fact]
    public void ModuleRegistersTheSixFamilies()
    {
        using var provider = ItemFamilyFactory.CreateProvider();

        var families = provider.GetServices<ISentenceFamily<ItemSummaryFacts>>().ToList();

        Assert.Equal(6, families.Count);
        Assert.Equal(6, families.Select(family => family.Key).Distinct(StringComparer.Ordinal).Count());
    }

    [GeneratedRegex(@"\{([A-Za-z][A-Za-z0-9]*)\}")]
    private static partial Regex TokenPattern();
}
