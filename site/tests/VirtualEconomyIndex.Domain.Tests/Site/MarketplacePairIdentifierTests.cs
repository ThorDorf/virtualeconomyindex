using VirtualEconomyIndex.Domain.Site;

namespace VirtualEconomyIndex.Domain.Tests.Site;

public sealed class MarketplacePairIdentifierTests
{
    [Theory]
    [InlineData(1, 2)]
    [InlineData(2, 1)]
    [InlineData(short.MaxValue, short.MaxValue)]
    public void A_pair_can_be_read_back(short first, short second) =>
        Assert.Equal((first, second), MarketplacePairIdentifier.Split(MarketplacePairIdentifier.Combine(first, second)));
}
