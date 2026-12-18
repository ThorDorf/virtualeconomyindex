using VirtualEconomyIndex.Web.Seo.DescriptiveText.Engine;

namespace VirtualEconomyIndex.Web.Tests.Seo.DescriptiveText.Engine;

public sealed class StablePhrasingSelectorTests
{
    // Expected values computed independently from the published FNV-1a definition; they must never change, because a
    // change would reword every released page.
    [Theory]
    [InlineData("Trend", 1L, 4, 1)]
    [InlineData("CheapestMarketplace", 42L, 4, 1)]
    [InlineData("Liquidity", 123456789L, 5, 3)]
    [InlineData("Trend", 2L, 4, 0)]
    [InlineData("Trend", 3L, 4, 3)]
    public void SelectReturnsFixedIndexes(string familyKey, long pageIdentifier, int phrasingCount, int expected)
    {
        for (var call = 0; call < 2; call++)
        {
            Assert.Equal(expected, StablePhrasingSelector.Select(familyKey, pageIdentifier, phrasingCount));
        }
    }

    [Fact]
    public void HashMatchesTheFowlerNollVoReferenceValues()
    {
        Assert.Equal(0xcbf29ce484222325UL, StablePhrasingSelector.Hash([]));
        Assert.Equal(0xaf63dc4c8601ec8cUL, StablePhrasingSelector.Hash("a"u8));
        Assert.Equal(0x9a0886bc61579d3dUL, StablePhrasingSelector.Hash("Trend:1"u8));
    }

    [Fact]
    public void NoPhrasingTakesMoreThanFortyPercentOfFiveHundredPages()
    {
        var family = new TestSentenceFamily("Trend", 10);

        var share = PhrasingDistribution.MaximumShare(family, Enumerable.Range(1, 500).Select(identifier => (long)identifier));

        Assert.True(share <= 0.40, $"One phrasing took {share:P1} of the pages.");
    }

    [Fact]
    public void ZeroPhrasingsThrows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => StablePhrasingSelector.Select("Trend", 1, 0));
    }
}
