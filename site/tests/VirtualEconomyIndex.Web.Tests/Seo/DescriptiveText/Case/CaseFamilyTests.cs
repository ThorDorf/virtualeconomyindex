using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Case;
using VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.CaseFamilies;

public sealed partial class CaseFamilyTests
{
    private const double MaximumPhrasingShare = 0.40;
    private const int SampleSize = 500;

    /// <summary>Tokens that carry a number the site computed; each phrasing must contain at least one.</summary>
    private static readonly HashSet<string> NumericTokens = new(StringComparer.Ordinal)
    {
        "percent", "price", "expectedValue", "low", "high", "count", "topPercent", "itemPercent", "date"
    };

    /// <summary>Words that no phrasing may contain (POS-5), checked as substrings so "window" and "opened" fail too.</summary>
    private static readonly string[] ForbiddenWords = ["open", "unbox", "win", "gamble", "profit", "buy", "sell", "invest", "should", "will", "forecast", "predict", "recommend"];

    public static TheoryData<string> FamilyKeys() =>
        new(CaseFamilyFactory.CreateFamilies().Select(family => family.Key));

    private static ISentenceFamily<CaseSummaryFacts> Family(string key) =>
        CaseFamilyFactory.CreateFamilies().Single(family => family.Key == key);

    private static IDataSummaryBuilder<CaseSummaryFacts> Builder(IServiceScope scope) =>
        scope.ServiceProvider.GetRequiredService<IDataSummaryBuilder<CaseSummaryFacts>>();

    [Fact]
    public void OrdersAreInStepsOfTen()
    {
        var orders = CaseFamilyFactory.CreateFamilies().Select(family => family.Order).ToList();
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
    public void EveryFamilyHasFourPhrasingsWithANumericTokenAndNoForbiddenWords(string key)
    {
        var phrasings = CaseFamilyFactory.ReadPhrasings(Family(key));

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
        var facts = CaseFamilyFactory.CompleteFacts();
        var family = Family(key);
        facts = ApplyingFacts(key, facts);

        Assert.True(family.Applies(facts));
        var values = family.GetValues(facts);
        foreach (var phrasing in CaseFamilyFactory.ReadPhrasings(family))
        {
            Assert.NotNull(SentenceRenderer.Render(phrasing, values));
        }
    }

    [Fact]
    public void FactsWithOnlyNamesGiveZeroSentences()
    {
        using var provider = CaseFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();

        var summary = Builder(scope).Build(1, new CaseSummaryFacts("Revolution Case"), 3, 6);

        Assert.Empty(summary.Sentences);
        Assert.False(summary.MeetsMinimum);
    }

    [Fact]
    public void CompleteFactsGiveEnoughSentencesAndAreStable()
    {
        using var provider = CaseFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();

        var first = Builder(scope).Build(1234, CaseFamilyFactory.CompleteFacts(), 3, 6);
        var second = Builder(scope).Build(1234, CaseFamilyFactory.CompleteFacts(), 3, 6);

        Assert.Equal(5, first.Sentences.Count);
        Assert.True(first.MeetsMinimum);
        Assert.Equal(first.Sentences, second.Sentences);
        Assert.All(first.Sentences, sentence => Assert.Matches(@"\d", sentence));
    }

    [GeneratedRegex(@"\{([A-Za-z][A-Za-z0-9]*)\}")]
    private static partial Regex TokenPattern();

    private static CaseSummaryFacts ApplyingFacts(string key, CaseSummaryFacts facts) => key == "CaseRetiredSupply"
        ? facts with { IsInActiveDropPool = false, LeftDropPoolOn = new DateOnly(2025, 12, 5), ChangeSinceDropPoolExitPercent = 23.4m }
        : facts;

    [Fact]
    public void SupplyFamiliesNeverBothApply()
    {
        var retired = CaseFamilyFactory.CompleteFacts() with
        {
            IsInActiveDropPool = false,
            LeftDropPoolOn = new DateOnly(2025, 12, 5),
            ChangeSinceDropPoolExitPercent = 23.4m,
        };

        Assert.True(Family("CaseActiveSupply").Applies(CaseFamilyFactory.CompleteFacts()));
        Assert.False(Family("CaseRetiredSupply").Applies(CaseFamilyFactory.CompleteFacts()));
        Assert.False(Family("CaseActiveSupply").Applies(retired));
        Assert.True(Family("CaseRetiredSupply").Applies(retired));
    }

    [Fact]
    public void RetiredSupplyNamesTheDateAndDirection()
    {
        var family = Family("CaseRetiredSupply");
        var facts = CaseFamilyFactory.CompleteFacts() with
        {
            IsInActiveDropPool = false,
            LeftDropPoolOn = new DateOnly(2025, 12, 5),
            ChangeSinceDropPoolExitPercent = -23.4m,
        };

        var values = family.GetValues(facts);

        Assert.Equal("December 5, 2025", values["date"]);
        Assert.Equal("fallen", values["direction"]);
        Assert.Equal("23.4", values["percent"]);
        Assert.Equal(
            "The Revolution Case left the drop pool on December 5, 2025, and its price has fallen 23.4 percent since then.",
            SentenceRenderer.Render(CaseFamilyFactory.ReadPhrasings(family)[0], values));
        Assert.False(family.Applies(facts with { LeftDropPoolOn = null }));
        Assert.False(family.Applies(facts with { ChangeSinceDropPoolExitPercent = null }));
        Assert.False(family.Applies(facts with { ChangeSinceDropPoolExitPercent = 0.01m }));
    }

    [Fact]
    public void ExpectedValueUsesThePlaybookText()
    {
        var family = Family("CaseExpectedValue");
        var facts = CaseFamilyFactory.CompleteFacts();

        Assert.True(family.Applies(facts));
        Assert.False(family.Applies(facts with { ExpectedValue = null }));
        Assert.False(family.Applies(facts with { ReturnPercent = null }));
        Assert.False(family.Applies(facts with { CasePrice = null }));
        Assert.False(family.Applies(facts with { CasePrice = 0m }));
        Assert.Equal(
            "At today's prices the contents of one Revolution Case are worth $1.05 on average against a case price of $1.20, a return of 87.5 percent before the key cost.",
            SentenceRenderer.Render(CaseFamilyFactory.ReadPhrasings(family)[0], family.GetValues(facts)));
    }

    [Fact]
    public void ValueConcentrationNeedsAllFourNumbersAndSeveralItems()
    {
        var family = Family("CaseValueConcentration");
        var facts = CaseFamilyFactory.CompleteFacts();

        Assert.True(family.Applies(facts));
        Assert.False(family.Applies(facts with { TopItemCount = 1 }));
        Assert.False(family.Applies(facts with { TopItemName = null }));
        Assert.False(family.Applies(facts with { TopItemsValueSharePercent = null }));
        Assert.False(family.Applies(facts with { TopItemValueSharePercent = null }));
        Assert.Equal(
            "71.3 percent of the expected value comes from 3 items; the M4A4 | Temukau alone accounts for 38.4 percent.",
            SentenceRenderer.Render(CaseFamilyFactory.ReadPhrasings(family)[0], family.GetValues(facts)));
    }

    [Fact]
    public void TrendAppliesToAnySizeThatRoundsAboveZero()
    {
        var family = Family("CaseTrend");
        var facts = CaseFamilyFactory.CompleteFacts();

        Assert.True(family.Applies(facts with { ThirtyDayChangePercent = 0.1m }));
        Assert.True(family.Applies(facts with { ThirtyDayChangePercent = -250m }));
        Assert.False(family.Applies(facts with { ThirtyDayChangePercent = 0m }));
        Assert.False(family.Applies(facts with { ThirtyDayChangePercent = null }));
        Assert.Equal("fallen", family.GetValues(facts)["direction"]);
        Assert.Equal("risen", family.GetValues(facts with { ThirtyDayChangePercent = 2m })["direction"]);
    }

    [Fact]
    public void CheapestMarketplaceNeedsTwoMarketplacesAndARealGap()
    {
        var family = Family("CaseCheapestMarketplace");
        var facts = CaseFamilyFactory.CompleteFacts();

        Assert.True(family.Applies(facts));
        Assert.False(family.Applies(facts with { MarketplaceCount = 1 }));
        Assert.False(family.Applies(facts with { HighestPrice = facts.LowestPrice }));
        Assert.False(family.Applies(facts with { LowestPrice = null }));
        Assert.False(family.Applies(facts with { CheapestMarketplaceName = null }));
        Assert.Equal("24.1", family.GetValues(facts)["percent"]);
    }

    [Fact]
    public void RetiredCaseWithCompleteFactsGivesFiveSentences()
    {
        using var provider = CaseFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();
        var facts = ApplyingFacts("CaseRetiredSupply", CaseFamilyFactory.CompleteFacts());

        var summary = Builder(scope).Build(99, facts, 3, 6);

        Assert.Equal(5, summary.Sentences.Count);
        Assert.Contains(summary.Sentences, sentence => sentence.Contains("December 5, 2025", StringComparison.Ordinal));
    }

    [Fact]
    public void WithoutAnExpectedValueThreeOtherFamiliesAreNeeded()
    {
        using var provider = CaseFamilyFactory.CreateProvider();
        using var scope = provider.CreateScope();
        var noValue = CaseFamilyFactory.CompleteFacts() with { ExpectedValue = null, ReturnPercent = null };

        var four = Builder(scope).Build(5, noValue, 3, 6);
        var three = Builder(scope).Build(5, noValue with { ThirtyDayChangePercent = null }, 3, 6);
        var two = Builder(scope).Build(5, noValue with { ThirtyDayChangePercent = null, MarketplaceCount = 1 }, 3, 6);

        Assert.Equal(4, four.Sentences.Count);
        Assert.True(four.MeetsMinimum);
        Assert.Equal(3, three.Sentences.Count);
        Assert.True(three.MeetsMinimum);
        Assert.Equal(2, two.Sentences.Count);
        Assert.False(two.MeetsMinimum);
    }

    [Fact]
    public void ModuleRegistersTheSixFamilies()
    {
        using var provider = CaseFamilyFactory.CreateProvider();

        var families = provider.GetServices<ISentenceFamily<CaseSummaryFacts>>().ToList();

        Assert.Equal(6, families.Count);
        Assert.Equal(6, families.Select(family => family.Key).Distinct(StringComparer.Ordinal).Count());
    }
}
