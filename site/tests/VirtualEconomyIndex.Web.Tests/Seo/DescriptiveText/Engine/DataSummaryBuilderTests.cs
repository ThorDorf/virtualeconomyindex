using Microsoft.Extensions.Localization;
using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

public sealed class DataSummaryBuilderTests
{
    private static DataSummaryBuilder<TestSummaryFacts> CreateBuilder(
        IStringLocalizerFactory? localizerFactory = null,
        params ISentenceFamily<TestSummaryFacts>[] families) =>
        new(families, localizerFactory ?? FakeStringLocalizerFactory.WithFourPhrasings());

    [Fact]
    public void SameIdentifierAndFactsGiveIdenticalText()
    {
        var builder = CreateBuilder(null, new TestSentenceFamily("Trend", 10), new TestSentenceFamily("Liquidity", 20));

        var first = builder.Build(4711, new TestSummaryFacts(), 1, 6);
        var second = builder.Build(4711, new TestSummaryFacts(), 1, 6);

        Assert.Equal(first.Sentences, second.Sentences);
        Assert.Equal(2, first.Sentences.Count);
    }

    [Fact]
    public void IdentifiersOneToTwentyProduceDifferentPhrasings()
    {
        var builder = CreateBuilder(null, new TestSentenceFamily("Trend", 10));

        var distinct = Enumerable.Range(1, 20)
            .Select(identifier => builder.Build(identifier, new TestSummaryFacts(), 1, 1).Sentences.Single())
            .Distinct(StringComparer.Ordinal)
            .Count();

        Assert.True(distinct >= 2, $"Only {distinct} phrasing was used.");
    }

    [Fact]
    public void FamiliesAreTakenInOrder()
    {
        var builder = CreateBuilder(null, new TestSentenceFamily("Late", 30), new TestSentenceFamily("Early", 10), new TestSentenceFamily("Middle", 20));

        var summary = builder.Build(1, new TestSummaryFacts(), 1, 6);

        Assert.Collection(
            summary.Sentences,
            sentence => Assert.Contains("Early", sentence, StringComparison.Ordinal),
            sentence => Assert.Contains("Middle", sentence, StringComparison.Ordinal),
            sentence => Assert.Contains("Late", sentence, StringComparison.Ordinal));
    }

    [Fact]
    public void FamilyThatDoesNotApplyIsSkipped()
    {
        var builder = CreateBuilder(null, new TestSentenceFamily("Trend", 10));

        var summary = builder.Build(1, new TestSummaryFacts(Applies: false), 0, 6);

        Assert.Empty(summary.Sentences);
    }

    [Fact]
    public void MissingValueDropsTheSentence()
    {
        var builder = CreateBuilder(null, new TestSentenceFamily("Trend", 10), new TestSentenceFamily("Liquidity", 20));

        var summary = builder.Build(1, new TestSummaryFacts(Price: null), 0, 6);

        Assert.Empty(summary.Sentences);
    }

    [Fact]
    public void MaximumCutsTheSummary()
    {
        var builder = CreateBuilder(
            null,
            new TestSentenceFamily("First", 10),
            new TestSentenceFamily("Second", 20),
            new TestSentenceFamily("Third", 30),
            new TestSentenceFamily("Fourth", 40));

        var summary = builder.Build(1, new TestSummaryFacts(), 1, 2);

        Assert.Equal(2, summary.Sentences.Count);
        Assert.Contains("First", summary.Sentences[0], StringComparison.Ordinal);
        Assert.Contains("Second", summary.Sentences[1], StringComparison.Ordinal);
    }

    [Fact]
    public void MeetsMinimumIsFalseBelowTheMinimum()
    {
        var builder = CreateBuilder(null, new TestSentenceFamily("Trend", 10), new TestSentenceFamily("Liquidity", 20));

        Assert.False(builder.Build(1, new TestSummaryFacts(), 3, 6).MeetsMinimum);
        Assert.True(builder.Build(1, new TestSummaryFacts(), 2, 6).MeetsMinimum);
    }

    [Fact]
    public void ThreePhrasingsThrowNamingTheFamily()
    {
        var builder = CreateBuilder(null, new TestSentenceFamily("Trend", 10, "Phrasing1", "Phrasing2", "Phrasing3"));

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build(1, new TestSummaryFacts(), 0, 6));

        Assert.Contains("'Trend'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void FamilyWithTooFewPhrasingsThrowsEvenWhenItDoesNotApply()
    {
        var builder = CreateBuilder(null, new TestSentenceFamily("Trend", 10, "Phrasing1", "Phrasing2", "Phrasing3"));

        Assert.Throws<InvalidOperationException>(() => builder.Build(1, new TestSummaryFacts(Applies: false), 0, 6));
    }

    [Fact]
    public void MissingResourceThrowsNamingTheFamily()
    {
        var builder = CreateBuilder(null, new TestSentenceFamily("Trend", 10, "Phrasing1", "Phrasing2", "Phrasing3", "Missing"));

        var exception = Assert.Throws<InvalidOperationException>(() => builder.Build(1, new TestSummaryFacts(), 0, 6));

        Assert.Contains("'Trend'", exception.Message, StringComparison.Ordinal);
        Assert.Contains("'Missing'", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void MaximumBelowMinimumThrows()
    {
        var builder = CreateBuilder(null, new TestSentenceFamily("Trend", 10));

        Assert.Throws<ArgumentOutOfRangeException>(() => builder.Build(1, new TestSummaryFacts(), 3, 2));
    }
}
