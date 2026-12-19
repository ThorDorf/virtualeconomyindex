using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Group;
using VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Group;

public sealed partial class GroupFamilyTests
{
    private const double MaximumPhrasingShare = 0.40;
    private const int SampleSize = 500;

    /// <summary>Tokens that carry a number the site computed; each phrasing must contain at least one.</summary>
    private static readonly HashSet<string> NumericTokens = new(StringComparer.Ordinal)
    {
        "percent", "count", "median", "cheapestPrice", "dearestPrice"
    };

    /// <summary>Words that no phrasing may contain (POS-5), checked as substrings so "window" and "opened" fail too.</summary>
    private static readonly string[] ForbiddenWords = ["open", "unbox", "win", "gamble", "profit", "buy", "sell", "invest", "should", "will", "forecast", "predict", "recommend"];

    public static TheoryData<string> FamilyKeys() =>
        new(GroupFamilyFactory.CreateFamilies().Select(family => family.Key));

    private static ISentenceFamily<GroupSummaryFacts> Family(string key) =>
        GroupFamilyFactory.CreateFamilies().Single(family => family.Key == key);

    private static IDataSummaryBuilder<GroupSummaryFacts> Builder(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IDataSummaryBuilder<GroupSummaryFacts>>();

    [Fact]
    public void OrdersAreInStepsOfTen()
    {
        var orders = GroupFamilyFactory.CreateFamilies().Select(family => family.Order).ToList();
        Assert.Equal([10, 20, 30, 40], orders);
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
    public void EveryFamilyHasFourPhrasingsWithANumericTokenAndNoForbiddenWords(string key)
    {
        var phrasings = GroupFamilyFactory.ReadPhrasings(Family(key));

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
        var facts = GroupFamilyFactory.CompleteFacts();
        var family = Family(key);
        facts = ApplyingFacts(key, facts);

        Assert.True(family.Applies(facts));
        var values = family.GetValues(facts);
        foreach (var phrasing in GroupFamilyFactory.ReadPhrasings(family))
        {
            Assert.NotNull(SentenceRenderer.Render(phrasing, values));
        }
    }

    [Fact]
    public void FactsWithOnlyNamesGiveZeroSentences()
    {
        using var provider = GroupFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();

        var summary = Builder(scope).Build(1, new GroupSummaryFacts("The Phoenix Collection", PricedItemCount: 12), 2, 4);

        Assert.Empty(summary.Sentences);
        Assert.False(summary.MeetsMinimum);
    }

    [Fact]
    public void CompleteFactsGiveEnoughSentencesAndAreStable()
    {
        using var provider = GroupFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();

        var first = Builder(scope).Build(1234, GroupFamilyFactory.CompleteFacts(), 2, 4);
        var second = Builder(scope).Build(1234, GroupFamilyFactory.CompleteFacts(), 2, 4);

        Assert.Equal(3, first.Sentences.Count);
        Assert.True(first.MeetsMinimum);
        Assert.Equal(first.Sentences, second.Sentences);
        Assert.All(first.Sentences, sentence => Assert.Matches(@"\d", sentence));
    }

    [GeneratedRegex(@"\{([A-Za-z][A-Za-z0-9]*)\}")]
    private static partial Regex TokenPattern();

    private static GroupSummaryFacts ApplyingFacts(string key, GroupSummaryFacts facts) => key == "GroupFlatTrend"
        ? facts with { ThirtyDayMedianChangePercent = 1.2m }
        : facts;

    [Fact]
    public void TheConfigurationFragmentHoldsTheDefault()
    {
        Assert.Equal(3m, GroupFamilyFactory.Options.FlatTrendPercent);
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
        var facts = GroupFamilyFactory.CompleteFacts() with { ThirtyDayMedianChangePercent = (decimal)change };

        var trend = Family("GroupTrend").Applies(facts);
        var flat = Family("GroupFlatTrend").Applies(facts);

        Assert.True(trend ^ flat);
    }

    [Fact]
    public void TrendAndFlatTrendNeedTheChange()
    {
        var facts = GroupFamilyFactory.CompleteFacts() with { ThirtyDayMedianChangePercent = null };

        Assert.False(Family("GroupTrend").Applies(facts));
        Assert.False(Family("GroupFlatTrend").Applies(facts));
    }

    [Fact]
    public void TrendNamesTheDirection()
    {
        var family = Family("GroupTrend");
        var risen = family.GetValues(GroupFamilyFactory.CompleteFacts());
        var fallen = family.GetValues(GroupFamilyFactory.CompleteFacts() with { ThirtyDayMedianChangePercent = -8.0m });

        Assert.Equal("risen", risen["direction"]);
        Assert.Equal("fallen", fallen["direction"]);
        Assert.Equal("8.0", fallen["percent"]);
    }

    [Fact]
    public void SizeNeedsSeveralItemsAndAMedian()
    {
        var family = Family("GroupSize");
        var facts = GroupFamilyFactory.CompleteFacts();

        Assert.True(family.Applies(facts));
        Assert.False(family.Applies(facts with { PricedItemCount = 1 }));
        Assert.False(family.Applies(facts with { MedianPrice = null }));
        Assert.Equal(
            "The Phoenix Collection has 12 priced items, with a median price of $18.00.",
            SentenceRenderer.Render(GroupFamilyFactory.ReadPhrasings(family)[0], family.GetValues(facts)));
    }

    [Fact]
    public void RangeNeedsBothItemsAndPrices()
    {
        var family = Family("GroupRange");
        var facts = GroupFamilyFactory.CompleteFacts();

        Assert.True(family.Applies(facts));
        Assert.False(family.Applies(facts with { CheapestItemName = null }));
        Assert.False(family.Applies(facts with { DearestItemPrice = null }));
        Assert.False(family.Applies(facts with { DearestItemPrice = 0.05m }));
        Assert.Equal(
            "Prices range from $0.12 for the P250 | Sand Dune to $45.00 for the AK-47 | Redline.",
            SentenceRenderer.Render(GroupFamilyFactory.ReadPhrasings(family)[0], family.GetValues(facts)));
    }

    [Fact]
    public void FlatFactsGiveThreeSentences()
    {
        using var provider = GroupFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();

        var summary = Builder(scope).Build(77, GroupFamilyFactory.CompleteFacts() with { ThirtyDayMedianChangePercent = -1.2m }, 2, 4);

        Assert.Equal(3, summary.Sentences.Count);
    }

    [Fact]
    public void OneFamilyIsBelowTheMinimumOfTwo()
    {
        using var provider = GroupFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();
        var facts = new GroupSummaryFacts("The Phoenix Collection", PricedItemCount: 12, MedianPrice: 18.00m);

        var summary = Builder(scope).Build(3, facts, 2, 4);

        Assert.Single(summary.Sentences);
        Assert.False(summary.MeetsMinimum);
    }

    [Fact]
    public void ModuleRegistersTheFourFamilies()
    {
        using var provider = GroupFamilyFactory.CreateProvider();

        var families = provider.GetServices<ISentenceFamily<GroupSummaryFacts>>().ToList();

        Assert.Equal(4, families.Count);
        Assert.Equal(4, families.Select(family => family.Key).Distinct(StringComparer.Ordinal).Count());
    }
}
